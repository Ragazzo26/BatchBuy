// BatchBuy localized helpers
(function () {
  // Confirm dialogs + global duplicate-submit guard
  document.addEventListener("submit", function (e) {
    var form = e.target;
    if (!(form instanceof HTMLFormElement)) return;

    var confirmMsg = form.getAttribute("data-confirm");
    if (confirmMsg && !window.confirm(confirmMsg)) {
      e.preventDefault();
      return;
    }

    // Prevent rapid repeated clicks on the same form while submitting (skip AJAX forms)
    if (form.classList.contains("js-featured-form") || form.dataset.ajaxForm === "true") return;
    if (form.dataset.submitting === "true") {
      e.preventDefault();
      return;
    }

    // Skip if browser HTML5 validation fails
    if (typeof form.checkValidity === "function" && !form.hasAttribute("novalidate") && !form.checkValidity()) {
      return;
    }

    var submitBtn = e.submitter || form.querySelector('button[type="submit"]');
    if (!submitBtn) return;

    form.dataset.submitting = "true";
    // Lock pointer events synchronously to block ultra-fast double-clicks before disabling
    submitBtn.style.pointerEvents = "none";
    // Defer disabling slightly so the browser includes submitter name/value in POST body
    window.setTimeout(function () {
      submitBtn.disabled = true;
      submitBtn.dataset.originalHtml = submitBtn.innerHTML;
      submitBtn.innerHTML =
        '<span class="spinner-border spinner-border-sm me-1" role="status" aria-hidden="true"></span>' +
        submitBtn.textContent.trim();
    }, 0);
  });

  // Restore button states when navigating back via bfcache
  window.addEventListener("pageshow", function () {
    document.querySelectorAll('form[data-submitting="true"]').forEach(function (form) {
      delete form.dataset.submitting;
      form.querySelectorAll("button").forEach(function (btn) {
        btn.disabled = false;
        btn.style.pointerEvents = "";
        if (btn.dataset.originalHtml) {
          btn.innerHTML = btn.dataset.originalHtml;
          delete btn.dataset.originalHtml;
        }
      });
    });
  });
})();
