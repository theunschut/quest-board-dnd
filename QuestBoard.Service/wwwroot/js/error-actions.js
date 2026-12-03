// Reveals the error page's Go back link when the browser has a page to go back to, and sends the click there.
// With no history, a link the server filled from a same-site page is left alone so it is simply followed; with
// neither, the link stays hidden. Properties only: nothing is written as markup and nothing is exposed globally.

document.querySelectorAll('[data-history-back]').forEach(function (link) {
    if (window.history.length > 1) {
        link.hidden = false;
    }

    link.addEventListener('click', function (event) {
        if (window.history.length > 1) {
            event.preventDefault();
            window.history.back();
        }
    });
});
