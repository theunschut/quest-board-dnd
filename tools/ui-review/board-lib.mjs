// Helpers shared by the error-row sweep and the leak probe: choosing the active board through the picker (the way a member
// does), reading the active board name and the switch banner from a rendered page.
//   selectBoard(page, base, name)   open the picker and click the board named `name`; a viewer with a single board is routed
//                                   past the picker, which leaves that board active.
//   boardName(page)                 the active board name the nav shows (the link to the picker carries it)
//   hasSwitchBanner(page)           whether the one-shot "Switched board" banner is on the page
//   nextPage(page, base)            GET /quests as a plain link click and report { board, banner } (consumes a pending banner)
export async function selectBoard(page, base, name) {
  await page.goto(`${base}/groups/pick`, { waitUntil: 'load' });
  const target = page.getByText(name, { exact: true }).locator('visible=true');
  if (await target.count() > 0) {
    await Promise.all([page.waitForLoadState('load'), target.first().click()]);
    await page.waitForLoadState('networkidle');
  }
}

export const boardName = page => page.evaluate(() => {
  const a = [...document.querySelectorAll('a')].find(x => (x.getAttribute('href') || '') === '/GroupPicker/Index');
  return a ? a.textContent.trim().replace(/\s+/g, ' ') : null;
});

export const hasSwitchBanner = page => page.evaluate(() => !!document.querySelector('.board-switch-toast'));

export async function nextPage(page, base) {
  const r = await page.goto(`${base}/quests`, { waitUntil: 'networkidle' });
  return { status: r?.status() ?? null, url: new URL(page.url()).pathname, board: await boardName(page), banner: await hasSwitchBanner(page) };
}
