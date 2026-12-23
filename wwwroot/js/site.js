// BatchBuy localized helpers
(function () {
  // Confirm dialogs for forms with data-confirm attribute
  document.addEventListener("submit", function (e) {
    const msg = e.target.getAttribute("data-confirm");
    if (msg && !window.confirm(msg)) {
      e.preventDefault();
    }
  });
})();
