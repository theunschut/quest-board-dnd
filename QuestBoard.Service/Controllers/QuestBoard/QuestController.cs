using AutoMapper;
using QuestBoard.Domain.Enums;
using QuestBoard.Domain.Extensions;
using QuestBoard.Domain.Interfaces;
using QuestBoard.Domain.Models;
using QuestBoard.Domain.Models.QuestBoard;
using QuestBoard.Service.Extensions;
using QuestBoard.Service.Filters;
using QuestBoard.Service.ViewModels.CalendarViewModels;
using QuestBoard.Service.ViewModels.QuestViewModels;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace QuestBoard.Service.Controllers.QuestBoard;

[BoardPage(BoardPage.Quests)]
public class QuestController(
    IUserService userService,
    IMapper mapper,
    IPlayerSignupService playerSignupService,
    IQuestService questService,
    ICharacterService characterService,
    IReminderJobDispatcher reminderJobDispatcher,
    IActiveGroupContext activeGroupContext,
    IGroupService groupService,
    IBoardClock boardClock,
    ILinkedCalendarService linkedCalendarService,
    IMoveControlService moveControlService,
    IBoardPageResolver boardPageResolver
    ) : Controller
{
    [HttpGet]
    [Route("quests")]
    [Authorize]
    public async Task<IActionResult> Index(CancellationToken token = default)
    {
        // Get current user if authenticated to check if they're a DM and for signup status
        string? currentUserName = null;
        int? currentUserId = null;
        Role userRole = Role.Player; // Default to Player role

        var userEntity = await userService.GetUserAsync(User);
        if (userEntity != null)
        {
            var user = await userService.GetByIdAsync(userEntity.Id, token);
            currentUserName = user?.Name;
            currentUserId = user?.Id;

            // Determine user role for quest filtering. SuperAdmin has no active group by design
            // (ActiveGroupContextExtensions.RequireActiveGroupId's documented contract), so only
            // require a concrete group id for the non-SuperAdmin path — GetEffectiveGroupRoleAsync
            // short-circuits SuperAdmin to GroupRole.Admin without ever using the group id.
            var role = User.IsInRole("SuperAdmin")
                ? GroupRole.Admin
                : await userService.GetEffectiveGroupRoleAsync(User, activeGroupContext.RequireActiveGroupId());

            if (role == GroupRole.Admin)
                userRole = Role.Admin;
            else if (role == GroupRole.DungeonMaster)
                userRole = Role.DungeonMaster;
        }

        // Get quests filtered by user role
        var isAdminOrDm = userRole == Role.Admin || userRole == Role.DungeonMaster;
        var quests = await questService.GetQuestsWithSignupsForRoleAsync(isAdminOrDm, token);

        ViewBag.CurrentUserName = currentUserName;
        ViewBag.CurrentUserId = currentUserId;
        ViewBag.BoardType = await GetActiveBoardTypeAsync(token);
        // The status badge decides "Done" against a floating wall-clock game night, so the view
        // is handed the board's own today rather than reading a clock itself.
        ViewBag.BoardToday = boardClock.Today;
        return View(quests);
    }

    [HttpGet]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Create(CancellationToken token = default)
    {
        // Get current user
        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        ViewBag.BoardType = await GetActiveBoardTypeAsync(token);
        return View(new QuestViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Create(QuestViewModel viewModel, CancellationToken token = default)
    {
        // Get current user
        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Automatically set the current user as the DM
        viewModel.DungeonMasterId = currentUser.Id;

        // BoardType is always resolved server-side from the active group, never trusted
        // from the posted form.
        var boardType = await GetActiveBoardTypeAsync(token);
        if (boardType == BoardType.OneShot && (viewModel.ProposedDates == null || viewModel.ProposedDates.Count == 0))
        {
            ModelState.AddModelError(nameof(viewModel.ProposedDates), "At least one proposed date is required.");
        }
        else if (boardType == BoardType.Campaign)
        {
            // Campaign quests have no date picker or per-quest signup — silently override
            // any posted values with fixed defaults regardless of what the client sent.
            viewModel.ProposedDates = [];
            viewModel.ChallengeRating = 1;
            viewModel.TotalPlayerCount = 0;
            viewModel.DungeonMasterSession = false;
        }

        if (!ModelState.IsValid)
        {
            ViewBag.BoardType = boardType;
            return View(viewModel);
        }

        // Create Quest entity from ViewModel using AutoMapper
        var quest = mapper.Map<Quest>(viewModel);

        // Tag the quest to the active group so it is visible on the correct board
        // (QuestEntity is scoped by a global query filter on GroupId).
        quest.GroupId = activeGroupContext.RequireActiveGroupId();

        // Set Quest reference for all ProposedDates
        foreach (var proposedDate in quest.ProposedDates)
        {
            proposedDate.Quest = quest;
            proposedDate.QuestId = quest.Id;
        }

        await questService.AddAsync(quest, token);

        return RedirectToAction("Index");
    }

    [HttpGet]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Edit(int id, CancellationToken token = default)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id, token);

        if (quest == null)
        {
            return NotFound();
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Check if current user is the quest's DM
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        var dms = await userService.GetAllDungeonMastersAsync(token);
        var questViewModel = mapper.Map<QuestViewModel>(quest);

        // Allow editing proposed dates even with signups (service will handle it intelligently)
        var canEditProposedDates = true;
        var hasExistingSignups = quest.PlayerSignups.Any();

        ViewBag.BoardType = await GetActiveBoardTypeAsync(token);

        return View(new EditQuestViewModel
        {
            Id = quest.Id,
            Quest = questViewModel,
            DungeonMasters = dms,
            CanEditProposedDates = canEditProposedDates,
            HasExistingSignups = hasExistingSignups,
            IsFinalized = quest.IsFinalized
        });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Edit(int id, EditQuestViewModel viewModel, CancellationToken token = default)
    {
        if (id != viewModel.Id)
        {
            return BadRequest();
        }

        var existingQuest = await questService.GetQuestWithDetailsAsync(id, token);

        if (existingQuest == null)
        {
            return NotFound();
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Check if current user is the quest's DM
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, existingQuest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        // Allow editing of proposed dates even with signups (service will handle it intelligently)
        var canEditProposedDates = true;
        var hasExistingSignups = existingQuest.PlayerSignups.Any();
        viewModel.CanEditProposedDates = canEditProposedDates;
        viewModel.HasExistingSignups = hasExistingSignups;
        viewModel.IsFinalized = existingQuest.IsFinalized;

        // BoardType is always resolved server-side from the active group, never trusted
        // from the posted form. Resolved before the validation check so a re-rendered
        // Edit form (on a validation failure) can hide Campaign-irrelevant fields without
        // throwing, and reused below for the Campaign sanitization.
        var boardType = await GetActiveBoardTypeAsync(token);

        // A finalized quest already has a locked-in roster; lowering the seat count below
        // the number of players already selected would leave the quest over capacity with
        // no mechanism to reconcile it, so reject the edit instead of silently dropping anyone.
        // Scoped to non-Campaign boards: TotalPlayerCount is hidden from the Campaign Edit form
        // and always model-binds to 0, which would otherwise always trip this guard for a quest
        // that is (abnormally) both IsFinalized and on a Campaign board.
        if (existingQuest.IsFinalized && boardType != BoardType.Campaign)
        {
            var selectedPlayerCount = existingQuest.PlayerSignups.Count(ps => ps.IsSelected && ps.Role == SignupRole.Player);
            if (viewModel.Quest.TotalPlayerCount < selectedPlayerCount)
            {
                ModelState.AddModelError(
                    "Quest.TotalPlayerCount",
                    $"Total Player Count cannot be less than the {selectedPlayerCount} players already selected for this quest.");
            }
        }

        if (!ModelState.IsValid)
        {
            var dms = await userService.GetAllDungeonMastersAsync(token);
            viewModel.DungeonMasters = dms;
            ViewBag.BoardType = boardType;
            return View(viewModel);
        }

        // Mirror the sanitization performed in Create so a Campaign quest can never
        // end up with DM-only-session/CR/player-count values.
        if (boardType == BoardType.Campaign)
        {
            viewModel.Quest.ChallengeRating = 1;
            viewModel.Quest.TotalPlayerCount = 0;
            viewModel.Quest.DungeonMasterSession = false;
            viewModel.Quest.ProposedDates = [];
        }

        await questService.UpdateQuestPropertiesWithNotificationsAsync(
            id,
            viewModel.Quest.Title,
            viewModel.Quest.Description,
            viewModel.Quest.Rewards,
            viewModel.Quest.ChallengeRating,
            viewModel.Quest.TotalPlayerCount,
            viewModel.Quest.DungeonMasterSession,
            !existingQuest.IsFinalized,
            existingQuest.IsFinalized ? null : viewModel.Quest.ProposedDates,
            token
        );

        return RedirectToAction("Manage", new { id });
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Delete(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);

        if (quest == null)
        {
            return NotFound();
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Check if current user is the quest's DM or an Admin
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        await questService.RemoveAsync(quest);

        return Ok();
    }

    [HttpGet]
    public async Task<IActionResult> Details(int id, CancellationToken token = default)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id, token);

        if (quest == null)
        {
            return NotFound();
        }

        // Get current user if authenticated
        User? currentUser = null;
        IList<Character>? userCharacters = null;
        if (User.Identity?.IsAuthenticated == true)
        {
            var userEntity = await userService.GetUserAsync(User);
            if (userEntity != null)
            {
                currentUser = await userService.GetByIdAsync(userEntity.Id, token);
                
                // Every character the caller owns on the board they are currently viewing,
                // whatever its status, so the signup/change pickers offer exactly what the
                // save path will accept. Board scoping comes from the entity's global query
                // filter, not from this method.
                if (currentUser != null)
                {
                    userCharacters = await characterService.GetCharactersByOwnerIdAsync(currentUser.Id, token);
                }
            }
        }

        // Check if current user is signed up
        ViewBag.IsPlayerSignedUp = currentUser != null && quest.PlayerSignups.Any(ps => ps.Player.Id == currentUser.Id);
        ViewBag.UserCharacters = userCharacters?.ToList() ?? new List<Character>();

        // Check if current user can manage this quest (DM or admin)
        var isQuestDm = currentUser != null && IsQuestOwner(currentUser, quest.DungeonMaster);
        GroupRole? viewerRole = currentUser != null ? await GetEffectiveRoleAsync() : null;
        var isAdmin = viewerRole == GroupRole.Admin;
        ViewBag.CanManage = isQuestDm || isAdmin;

        // The move control belongs to the platform super admin alone, so it keys on the role
        // itself rather than on CanManage (a board Admin or DM must never see it). The service
        // returns null when the board has nothing to move to, and the view then renders nothing.
        ViewBag.MoveControl = currentUser != null && User.IsInRole("SuperAdmin")
            ? await moveControlService.GetForQuestAsync(quest, currentUser.Id, token)
            : null;

        // Get all quests for calendar context
        var allQuests = await questService.GetQuestsForCalendarAsync(
            viewerRole is GroupRole.Admin or GroupRole.DungeonMaster, token);

        // The page's own quest is always on its own calendar, even when the viewer's tier hides
        // it elsewhere: opening a DM-only quest's page by URL is handled separately and must
        // not change here.
        if (allQuests.All(q => q.Id != quest.Id))
        {
            allQuests = [.. allQuests, quest];
        }

        // Get unique months that have proposed dates for this quest
        var monthsWithProposedDates = quest.ProposedDates
            .Select(pd => new { pd.Date.Year, pd.Date.Month })
            .Distinct()
            .OrderBy(m => m.Year).ThenBy(m => m.Month)
            .Select(m => new CalendarViewModel
            {
                Year = m.Year,
                Month = m.Month,
                Quests = allQuests.ToList()
            })
            .ToList();

        // One read covers every month shown, from the first day of the earliest proposed-date
        // month to the first day after the latest. The service returns nothing for a request
        // with no active board or no signed-in viewer. The board's own events are left unset on
        // purpose so they stay off this page while the linked boards' entries show.
        if (monthsWithProposedDates.Count > 0)
        {
            var first = monthsWithProposedDates[0];
            var last = monthsWithProposedDates[^1];
            var windowStart = new DateTime(first.Year, first.Month, 1);
            var windowEnd = new DateTime(last.Year, last.Month, 1).AddMonths(1);
            var linked = await linkedCalendarService.GetForViewerAsync(
                activeGroupContext.ActiveGroupId,
                currentUser?.Id,
                User.IsInRole("SuperAdmin"),
                windowStart,
                windowEnd,
                token);

            foreach (var month in monthsWithProposedDates)
            {
                month.LinkedQuests = [.. linked.Quests];
                month.LinkedEvents = [.. linked.Events];
                month.LinkedBoards = [.. linked.Boards];
            }
        }

        ViewBag.CalendarMonths = monthsWithProposedDates;
        ViewBag.IsDetailsPage = true;
        ViewBag.CurrentQuestId = id;
        ViewBag.CurrentUserId = currentUser?.Id;
        ViewBag.BoardType = await GetActiveBoardTypeAsync(token);
        ViewBag.BoardToday = boardClock.Today;

        var signup = new PlayerSignup
        {
            Quest = quest,
            Player = currentUser ?? new User { Name = "", Email = "" },
            DateVotes = [.. quest.ProposedDates.Select(x => new PlayerDateVote { ProposedDate = x, ProposedDateId = x.Id })],
        };

        return View(signup);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> Details(PlayerSignup signup, int selectedRole = 0)
    {
        if (signup.Quest?.Id == null || signup.Quest.Id == 0) return NotFound();
        var questId = signup.Quest.Id;

        var quest = await questService.GetQuestWithDetailsAsync(questId);
        if (quest == null || quest.IsFinalized)
            return NotFound();

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Check if user already signed up. Every failure below reports through TempData and a
        // redirect: ModelState does not survive a redirect, and neither Details view renders a
        // validation summary, so a model error here would leave the user staring at an
        // unchanged page with no explanation.
        if (quest.PlayerSignups.Any(ps => ps.Player.Id == user.Id))
        {
            TempData["Error"] = "You have already signed up for this quest.";
            return RedirectToAction("Details", new { id = questId });
        }

        // A quest date vote is Yes, Maybe or No; an answer that only events accept is refused here
        // before any signup is built.
        if (signup.DateVotes.Any(v => v.Vote.HasValue && !v.Vote.Value.IsQuestVote()))
        {
            TempData["Error"] = "A date vote can only be Yes, Maybe or No.";
            return RedirectToAction("Details", new { id = questId });
        }

        // Build the signup from the few values the form is meant to supply. Binding the posted
        // object wholesale would let a crafted request pre-select itself onto the roster, backdate
        // its place in the queue, attach an unsaved character graph that skips the character
        // check below, or cast votes on another quest's dates.
        var questDateIds = quest.ProposedDates.Select(pd => pd.Id).ToHashSet();
        var newSignup = new PlayerSignup
        {
            Player = user,
            Quest = quest,
            Role = (SignupRole)selectedRole,
            CharacterId = signup.CharacterId,
            DateVotes = signup.DateVotes
                .Where(v => questDateIds.Contains(v.ProposedDateId))
                .DistinctBy(v => v.ProposedDateId)
                .Select(v => new PlayerDateVote { ProposedDateId = v.ProposedDateId, Vote = v.Vote })
                .ToList()
        };

        // Validate character if selected. Ownership and board scope are the only gates — a
        // player may bring a Retired or Dead character to a signup, matching the
        // character-change path and the full list the pickers offer.
        if (newSignup.CharacterId.HasValue
            && await ResolveCharacterAssignmentAsync(newSignup.CharacterId.Value, user.Id) != CharacterAssignment.Assignable)
        {
            TempData["Error"] = "Invalid character selection.";
            return RedirectToAction("Details", new { id = questId });
        }

        await playerSignupService.AddAsync(newSignup);

        return RedirectToAction("Details", new { id = questId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> JoinFinalizedQuest(int questId, int? characterId = null, int selectedRole = 0)
    {
        var quest = await questService.GetQuestWithDetailsAsync(questId);
        if (quest == null || !quest.IsFinalized || quest.FinalizedDate == null)
            return NotFound();

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Check if user already signed up
        if (quest.PlayerSignups.Any(ps => ps.Player.Id == user.Id))
        {
            TempData["Error"] = "You have already signed up for this quest.";
            return RedirectToAction("Details", new { id = questId });
        }

        var role = (SignupRole)selectedRole;

        // Recompute space server-side - never trust client state. Player joins go to the
        // waitlist when full; AssistantDM/Spectator are always auto-approved, since no
        // capacity limit applies to those roles.
        var isPlayerRoleWithSpace = role != SignupRole.Player
            || quest.PlayerSignups.Where(ps => ps.IsSelected && ps.Role == SignupRole.Player).Count() < quest.TotalPlayerCount;

        // Validate character if selected. Ownership and board scope are the only gates — a
        // player may bring a Retired or Dead character to a signup, matching the
        // character-change path and the full list the pickers offer.
        if (characterId.HasValue
            && await ResolveCharacterAssignmentAsync(characterId.Value, user.Id) != CharacterAssignment.Assignable)
        {
            TempData["Error"] = "Invalid character selection.";
            return RedirectToAction("Details", new { id = questId });
        }

        // Find the finalized date's corresponding proposed date for vote creation
        var finalizedProposedDate = quest.ProposedDates
            .FirstOrDefault(pd => pd.Date.Date == quest.FinalizedDate.Value.Date);

        if (finalizedProposedDate == null)
        {
            TempData["Error"] = "Could not find the finalized date information.";
            return RedirectToAction("Details", new { id = questId });
        }

        // Create signup
        var signup = new PlayerSignup
        {
            Player = user,
            Quest = quest,
            CharacterId = characterId,
            Role = role,
            IsSelected = isPlayerRoleWithSpace, // Player joins the waitlist when full; AssistantDM/Spectator always auto-approved
            DateVotes = role == SignupRole.Spectator ? [] : // Spectators don't vote
                [new PlayerDateVote
                {
                    ProposedDateId = finalizedProposedDate.Id,
                    Vote = VoteType.Yes
                }]
        };

        await playerSignupService.AddAsync(signup);

        return RedirectToAction("Details", new { id = questId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> UpdateSignup(int questId, List<PlayerDateVote> dateVotes)
    {
        var quest = await questService.GetQuestWithDetailsAsync(questId);
        if (quest == null || quest.IsFinalized)
            return NotFound();

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Find the user's signup for this quest
        var playerSignup = quest.PlayerSignups.FirstOrDefault(ps => ps.Player.Id == user.Id);
        if (playerSignup == null)
        {
            return BadRequest("You are not signed up for this quest.");
        }

        if (dateVotes.Any(v => v.Vote.HasValue && !v.Vote.Value.IsQuestVote()))
        {
            return BadRequest("Invalid vote value.");
        }

        // Update the player's date votes
        await playerSignupService.UpdatePlayerDateVotesAsync(playerSignup.Id, dateVotes);

        return RedirectToAction("Details", new { id = questId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    [BoardPage(BoardPage.Characters)]
    public async Task<IActionResult> UpdateSignupCharacter(int questId, int? characterId)
    {
        var quest = await questService.GetQuestWithDetailsAsync(questId);
        if (quest == null)
            return NotFound();

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Find the user's signup for this quest. Losing your signup between opening the
        // picker and submitting it is something a player can hit without tampering — a
        // stale modal left open after revoking in another tab, or being dropped from a
        // finalized quest — so it gets a friendly redirect with a message rather than a
        // raw error response.
        var playerSignup = quest.PlayerSignups.FirstOrDefault(ps => ps.Player.Id == user.Id);
        if (playerSignup == null)
        {
            TempData["Error"] = "You are no longer signed up for this quest.";
            return RedirectToAction("Details", new { id = questId });
        }

        // Validate character if provided. Ownership and board scope are the only gates —
        // a player may bring a Retired or Dead character to a signup. A character that no
        // longer resolves is the same stale-modal race the missing-signup branch above
        // handles — deleted in another tab while the picker sat open — so it gets the same
        // friendly redirect rather than a raw error page. A character that does resolve but
        // is not the caller's to assign cannot come from any legitimate use of the picker,
        // so that stays a hard rejection.
        if (characterId.HasValue)
        {
            var assignment = await ResolveCharacterAssignmentAsync(characterId.Value, user.Id);

            if (assignment == CharacterAssignment.NotFound)
            {
                TempData["Error"] = "That character no longer exists.";
                return RedirectToAction("Details", new { id = questId });
            }

            if (assignment == CharacterAssignment.NotAssignable)
            {
                return BadRequest("Invalid character selection.");
            }
        }

        // Update the character. The signup was read a few statements ago, so it can still be
        // revoked in another tab before the write lands — this action is built around users
        // leaving a picker open, so treat losing that race as the same "you are no longer
        // signed up" state the check above reports rather than letting it surface as a crash.
        try
        {
            await playerSignupService.UpdateSignupCharacterAsync(playerSignup.Id, characterId);
        }
        catch (ArgumentException)
        {
            TempData["Error"] = "You are no longer signed up for this quest.";
            return RedirectToAction("Details", new { id = questId });
        }

        TempData["Success"] = characterId.HasValue
            ? "Character updated."
            : "Character removed from your signup.";

        return RedirectToAction("Details", new { id = questId });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> ChangeVote(int id, VoteType vote)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);
        if (quest == null || !quest.IsFinalized || quest.FinalizedDate == null)
            return BadRequest("Quest not found or not finalized.");

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Find the user's signup for this quest — never trust a client-supplied signup id
        var playerSignup = quest.PlayerSignups.FirstOrDefault(ps => ps.Player.Id == user.Id);
        if (playerSignup == null)
        {
            return BadRequest("You are not signed up for this quest.");
        }

        if (!Enum.IsDefined(typeof(VoteType), vote) || !vote.IsQuestVote())
        {
            return BadRequest("Invalid vote value.");
        }

        // Find the finalized date's corresponding proposed date
        var finalizedProposedDate = quest.ProposedDates
            .FirstOrDefault(pd => pd.Date.Date == quest.FinalizedDate.Value.Date);

        if (finalizedProposedDate == null)
        {
            return BadRequest("Could not find the finalized date information.");
        }

        // Voting is never rejected on capacity; the service decides selection vs waitlist.
        await questService.ChangeVoteAsync(id, playerSignup.Id, vote, finalizedProposedDate.Id);

        return Ok();
    }

    [HttpDelete]
    [ValidateAntiForgeryToken]
    [Authorize]
    public async Task<IActionResult> RevokeSignup(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);
        if (quest == null)
            return NotFound();

        // Get current authenticated user
        var user = await userService.GetUserAsync(User);
        if (user == null)
            return Challenge();

        // Find the user's signup for this quest
        var playerSignup = quest.PlayerSignups.FirstOrDefault(ps => ps.Player.Id == user.Id);
        if (playerSignup == null)
        {
            return BadRequest("You are not signed up for this quest.");
        }

        // Revoke the signup; the service captures whether the seat was selected
        // before deleting it, and promotes the top waitlisted player if it was.
        await questService.RevokeSignupAsync(id, playerSignup.Id);

        return Ok();
    }

    [HttpDelete("Quest/RemovePlayerSignup/{id}")]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "AdminOnly")]
    public async Task<IActionResult> RemovePlayerSignup(int id)
    {
        // Get the signup along with its parent Quest, so we can confirm the quest belongs
        // to the caller's active group before deleting anything.
        var signup = await playerSignupService.GetByIdWithQuestAsync(id);
        if (signup == null)
        {
            return NotFound();
        }

        // An Admin caller only has authority over their own active group's signups. Without
        // this check, an Admin in one group could delete a signup on another group's quest by
        // guessing its id, since the AdminOnly policy alone only confirms the caller's role.
        if (activeGroupContext.ActiveGroupId is not { } groupId || signup.Quest.GroupId != groupId)
        {
            return NotFound();
        }

        // Remove the player signup (this will cascade delete all associated votes)
        await playerSignupService.RemoveAsync(signup);

        return Ok();
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Finalize(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);
        if (quest == null || quest.IsFinalized) return NotFound();
        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null) return Challenge();
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin) return Forbid();
        if (!int.TryParse(Request.Form["SelectedDateId"], out var selectedDateId))
        { TempData["Error"] = "Please select a date."; return RedirectToAction("Manage", new { id }); }
        var selectedDate = quest.ProposedDates.FirstOrDefault(pd => pd.Id == selectedDateId);
        if (selectedDate == null)
        { TempData["Error"] = "Please select a date."; return RedirectToAction("Manage", new { id }); }
        var selectedPlayerIds = ParseSelectedPlayerIds(Request.Form["SelectedPlayerIds"]);
        var playerRoleCount = quest.PlayerSignups.Where(ps => selectedPlayerIds.Contains(ps.Id) && ps.Role == SignupRole.Player).Count();
        if (playerRoleCount > quest.TotalPlayerCount)
        { TempData["Error"] = $"Cannot select more than {quest.TotalPlayerCount} players."; return RedirectToAction("Manage", new { id }); }
        await questService.FinalizeQuestAsync(id, selectedDate.Date, selectedPlayerIds);
        return RedirectToAction("Details", new { id });
    }

    private static List<int> ParseSelectedPlayerIds(Microsoft.Extensions.Primitives.StringValues raw) =>
        raw.Where(s => !string.IsNullOrEmpty(s) && int.TryParse(s, out _))
           .Select(s => int.Parse(s!)).ToList();

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Open(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);

        if (quest == null || !quest.IsFinalized)
        {
            return NotFound();
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Verify DM authorization
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        // Open the quest using the specialized service method
        await questService.OpenQuestAsync(id);

        return RedirectToAction("Manage", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Close(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);

        if (quest == null || quest.IsClosed)
        {
            return NotFound();
        }

        // Close/Reopen only makes sense for campaign-board quests; never trust the
        // client-rendered button visibility to enforce this server-side.
        var boardType = await GetActiveBoardTypeAsync();
        if (boardType != BoardType.Campaign)
        {
            return BadRequest("Close is only supported for campaign quests.");
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Verify DM authorization
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        // Close the quest using the specialized service method
        await questService.CloseQuestAsync(id);

        return RedirectToAction("Manage", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Reopen(int id)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);

        if (quest == null || !quest.IsClosed)
        {
            return NotFound();
        }

        // Close/Reopen only makes sense for campaign-board quests; never trust the
        // client-rendered button visibility to enforce this server-side.
        var boardType = await GetActiveBoardTypeAsync();
        if (boardType != BoardType.Campaign)
        {
            return BadRequest("Reopen is only supported for campaign quests.");
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Verify DM authorization
        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        // Reopen the quest using the specialized service method
        await questService.ReopenQuestAsync(id);

        return RedirectToAction("Manage", new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> SendReminder(int id, bool forceResend = false, CancellationToken token = default)
    {
        var quest = await questService.GetQuestWithDetailsAsync(id);
        if (quest == null)
        {
            return NotFound();
        }

        if (!quest.IsFinalized)
        {
            TempData["Error"] = "Only finalized quests can send reminders.";
            return RedirectToAction("Manage", new { id });
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        var role = await GetEffectiveRoleAsync();
        if (!IsQuestOwner(currentUser, quest.DungeonMaster) && role != GroupRole.Admin)
        {
            return Forbid();
        }

        if (!quest.FinalizedDate.HasValue)
        {
            TempData["Error"] = "Quest has no finalized date. Please re-finalize the quest.";
            return RedirectToAction("Manage", new { id });
        }

        // DM trigger sends to Yes + Maybe voters for the finalized date only.
        // Filter by finalized proposed date to avoid including players who voted
        // Yes/Maybe on a different proposed date (a quest can have several proposed dates).
        var finalizedProposedDate = quest.ProposedDates
            .FirstOrDefault(pd => pd.Date.Date == quest.FinalizedDate.Value.Date);

        var eligibleSignups = quest.PlayerSignups
            .Where(ps => ps.DateVotes.Any(dv =>
                dv.ProposedDate?.Id == finalizedProposedDate?.Id &&
                (dv.Vote == VoteType.Yes || dv.Vote == VoteType.Maybe)))
            .ToList();

        if (eligibleSignups.Count == 0)
        {
            TempData["Error"] = "No eligible players found for this quest.";
            return RedirectToAction("Manage", new { id });
        }

        // Enqueue a fire-and-forget Hangfire job.
        // The job itself checks the ReminderLog per-player before sending (idempotency).
        // The forceResend flag (from the confirm button) bypasses the log check in the job.
        // Use the quest's own group id rather than the caller's ambient active group, since a
        // SuperAdmin sending a reminder has no active group selected but the quest still belongs
        // to a concrete group.
        reminderJobDispatcher.EnqueueSessionReminder(id, quest.GroupId, forceResend, useYesMaybeVoters: true);

        TempData["Success"] = $"Reminder queued for {eligibleSignups.Count} eligible players.";
        return RedirectToAction("Manage", new { id });
    }

    [HttpGet]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> Manage(int id, CancellationToken token = default)
    {
        var quest = await questService.GetQuestWithManageViewDetailsAsync(id, token);

        if (quest == null)
        {
            return NotFound();
        }

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
        {
            return Challenge();
        }

        // Check if current user is the quest's DM or an admin
        var isQuestDm = IsQuestOwner(currentUser, quest.DungeonMaster);
        var isAdmin = await GetEffectiveRoleAsync() == GroupRole.Admin;
        ViewBag.IsAuthorized = isQuestDm || isAdmin;
        ViewBag.IsAdmin = isAdmin;
        ViewBag.BoardType = await GetActiveBoardTypeAsync();
        ViewBag.BoardToday = boardClock.Today;

        // The move control belongs to the platform super admin alone, so it keys on that role
        // rather than on the board-level authorization above (a board Admin or DM must never see
        // it). A null state means the board has nothing to move to, and the view renders nothing.
        ViewBag.MoveControl = User.IsInRole("SuperAdmin")
            ? await moveControlService.GetForQuestAsync(quest, currentUser.Id, token)
            : null;

        return View(quest);
    }

    [HttpGet]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> CreateFollowUp(int id, CancellationToken token = default)
    {
        var original = await questService.GetQuestWithDetailsAsync(id, token);
        if (original == null)
            return NotFound();

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
            return Challenge();

        // Guard: only the quest's DM or an admin may create a follow-up
        var isQuestDm = IsQuestOwner(currentUser, original.DungeonMaster);
        var isAdmin = await GetEffectiveRoleAsync() == GroupRole.Admin;
        if (!isQuestDm && !isAdmin)
            return Forbid();

        // Guard: enforce at most one direct follow-up
        if (original.FollowUpQuest != null)
        {
            TempData["Error"] = "A follow-up quest already exists for this quest.";
            return RedirectToAction("Manage", new { id });
        }

        // Guard: only finalized quests can have a follow-up
        if (!original.IsFinalized)
        {
            TempData["Error"] = "Only finalized quests can have a follow-up created.";
            return RedirectToAction("Manage", new { id });
        }

        // Pre-fill view model: copy fields, append title, clear dates, reset DM session
        var viewModel = new FollowUpQuestViewModel
        {
            OriginalQuestId = original.Id,
            Title = $"{original.Title} - Part 2",
            Description = original.Description,
            ChallengeRating = original.ChallengeRating,
            TotalPlayerCount = original.TotalPlayerCount,
            DungeonMasterId = original.DungeonMasterId,
            DungeonMasterSession = false,
            ProposedDates = [],   // always empty
        };

        // List IsSelected=true players for the sidebar (display only)
        ViewBag.PreApprovedPlayers = original.PlayerSignups
            .Where(ps => ps.IsSelected)
            .Select(ps => new { ps.Player.Name })
            .ToList();

        return View(viewModel);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [Authorize(Policy = "DungeonMasterOnly")]
    public async Task<IActionResult> CreateFollowUp(int id, FollowUpQuestViewModel viewModel, CancellationToken token = default)
    {
        var original = await questService.GetQuestWithDetailsAsync(id, token);
        if (original == null)
            return NotFound();

        var currentUser = await userService.GetUserAsync(User);
        if (currentUser == null)
            return Challenge();

        // Guard: only the quest's DM or an admin may create a follow-up
        var isQuestDm = IsQuestOwner(currentUser, original.DungeonMaster);
        var isAdmin = await GetEffectiveRoleAsync() == GroupRole.Admin;
        if (!isQuestDm && !isAdmin)
            return Forbid();

        // Guard: enforce at most one direct follow-up
        if (original.FollowUpQuest != null)
        {
            TempData["Error"] = "A follow-up quest already exists for this quest.";
            return RedirectToAction("Manage", new { id });
        }

        // Guard: only finalized quests can have a follow-up
        if (!original.IsFinalized)
        {
            TempData["Error"] = "Only finalized quests can have a follow-up created.";
            return RedirectToAction("Manage", new { id });
        }

        // Require at least one proposed date
        if (!ModelState.IsValid || viewModel.ProposedDates == null || viewModel.ProposedDates.Count == 0)
        {
            if (viewModel.ProposedDates == null || viewModel.ProposedDates.Count == 0)
            {
                ModelState.AddModelError("ProposedDates",
                    "At least one proposed date is required before saving a follow-up quest.");
            }

            ViewBag.PreApprovedPlayers = original.PlayerSignups
                .Where(ps => ps.IsSelected)
                .Select(ps => new { ps.Player.Name })
                .ToList();

            return View(viewModel);
        }

        // Override OriginalQuestId from route to prevent form spoofing
        viewModel.OriginalQuestId = id;

        // Delegate the create-shell + apply-details + rollback-on-failure sequence to the service
        try
        {
            var newQuestId = await questService.CreateFollowUpQuestWithDetailsAsync(
                id,
                viewModel.Title,
                viewModel.Description,
                viewModel.Rewards,
                viewModel.ChallengeRating,
                viewModel.TotalPlayerCount,
                viewModel.DungeonMasterSession,
                viewModel.ProposedDates,
                token);

            return RedirectToAction("Manage", new { id = newQuestId });
        }
        catch (InvalidOperationException ex)
        {
            TempData["Error"] = ex.Message;
            ViewBag.PreApprovedPlayers = original.PlayerSignups
                .Where(ps => ps.IsSelected)
                .Select(ps => new { ps.Player.Name })
                .ToList();
            return View(viewModel);
        }
    }

    // SuperAdmin legitimately has no active group selected (see ActiveGroupContextExtensions'
    // documented contract), so short-circuit to Admin here rather than calling
    // RequireActiveGroupId(), which would throw for a SuperAdmin with no active group.
    private async Task<GroupRole?> GetEffectiveRoleAsync() =>
        User.IsInRole("SuperAdmin")
            ? GroupRole.Admin
            : await userService.GetEffectiveGroupRoleAsync(User, activeGroupContext.RequireActiveGroupId());

    // Resolves the active group's board type server-side. Never trust a client-posted
    // BoardType — a single lookup per render/mutation is fine since BoardType is immutable
    // per group and every quest on a board shares it. SuperAdmin legitimately has no active
    // group selected (see ActiveGroupContextExtensions' documented contract), so default to
    // OneShot rather than calling RequireActiveGroupId(), which would throw.
    private async Task<BoardType> GetActiveBoardTypeAsync(CancellationToken token = default)
    {
        if (activeGroupContext.ActiveGroupId is not { } groupId)
        {
            return BoardType.OneShot;
        }

        var group = await groupService.GetByIdAsync(groupId, token);
        return group?.BoardType ?? BoardType.OneShot;
    }

    // The outcome of validating a character a player wants to put on a signup. Every action
    // that writes the signup's CharacterId column runs the same gate, so the check lives in
    // one place; the outcomes stay distinct because callers report a vanished character
    // differently from one that was never theirs to assign.
    private enum CharacterAssignment
    {
        Assignable,
        NotFound,
        NotAssignable
    }

    // Characters are already scoped to the viewer's board one layer down by a model-level
    // query filter, so the board comparison here exists purely as insurance: if a future
    // query ever opts out of that filter, this is what keeps every character write safe. A
    // character from another board cannot be produced by any legitimate use of the pickers.
    private async Task<CharacterAssignment> ResolveCharacterAssignmentAsync(int characterId, int userId)
    {
        // A board that does not use characters cannot attach one to a signup, even from a stale
        // or crafted form.
        if (!(await boardPageResolver.GetAsync()).Serves(BoardPage.Characters))
        {
            return CharacterAssignment.NotAssignable;
        }

        var character = await characterService.GetCharacterWithDetailsAsync(characterId);
        if (character == null)
        {
            return CharacterAssignment.NotFound;
        }

        if (character.OwnerId != userId
            || activeGroupContext.ActiveGroupId is not { } groupId
            || character.GroupId != groupId)
        {
            return CharacterAssignment.NotAssignable;
        }

        return CharacterAssignment.Assignable;
    }

    // Id-based identity comparison for "is this the quest's DM" — deliberately avoids
    // currentUser.Equals(dungeonMaster), which is full value equality (Id, Name, Email, HasKey,
    // EmailConfirmed) and can silently return false if either operand comes from a lighter
    // projection missing one of those fields.
    private static bool IsQuestOwner(User currentUser, User? dungeonMaster) =>
        dungeonMaster != null && currentUser.Id == dungeonMaster.Id;
}
