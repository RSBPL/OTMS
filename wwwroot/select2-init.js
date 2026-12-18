(function () {
  if (window.otmsSelect2) return;

  function allSelects(root) {
    var scope = (root && root.querySelectorAll) ? root : document;
    return Array.prototype.slice.call(scope.querySelectorAll('select.form-select, select.form-control, select[data-select2="true"], select.ndr-select2'));
  }
  function hasJq() { return !!(window.jQuery && window.jQuery.fn && window.jQuery.fn.select2); }

  function initOne(el) {
    var $ = window.jQuery;
    if (el.classList.contains('no-select2')) return false;
    if (el.getAttribute('data-no-select2') === 'true') return false;

    // If a previous Select2 wrapper was destroyed by a Blazor re-render, re-create it.
    if ($(el).data('select2') && !el.classList.contains('select2-hidden-accessible')) {
      try { $(el).select2('destroy'); } catch (_) { }
    }
    if ($(el).data('select2')) return false;

    var inModal = !!el.closest('.modal');
    var parent = inModal ? $(el.closest('.modal-content')) : $(document.body);
    var placeholderOption = el.querySelector('option[value=""]');
    var placeholder = placeholderOption ? (placeholderOption.textContent || '').trim() : 'Select';
    if (!placeholder) placeholder = 'Select';

    try {
      $(el).select2({
        width: '100%',
        minimumResultsForSearch: 0,
        dropdownParent: parent,
        placeholder: placeholder,
        allowClear: false,
        dropdownAutoWidth: false,
        selectionCssClass: 'otms-select2-selection',
        dropdownCssClass: 'otms-select2-dropdown'
      });
    } catch (_) { return false; }

    $(el).off('change.otmsSelect2').on('change.otmsSelect2', function () {
      // Bridge Select2's jQuery-only change to a native event Blazor can hear,
      // guarded so re-dispatching cannot bounce back into this handler.
      if (el.__otmsChangeBridge) return;
      el.__otmsChangeBridge = true;
      try { el.dispatchEvent(new Event('change', { bubbles: true })); }
      finally { el.__otmsChangeBridge = false; }
    });
    return true;
  }

  function init(root) {
    if (!hasJq()) return 0;
    var count = 0;
    allSelects(root).forEach(function (el) {
      if (initOne(el)) count++;
    });
    return count;
  }

  function optionSignature(el) {
    var opts = el.options;
    var n = opts.length;
    var h1 = n;
    var h2 = 0;
    for (var i = 0; i < n; i++) {
      var t = (opts[i].value || '') + '\u0001' + (opts[i].text || '');
      for (var j = 0; j < t.length; j++) h1 = (h1 * 31 + t.charCodeAt(j)) | 0;
      h2 = (h2 * 17 + (opts[i].value || '').length) | 0;
    }
    return n + ':' + h1 + ':' + h2;
  }

  var lastSelectValues = new WeakMap();
  var lastOptionSignatures = new WeakMap();
  function refresh() {
    if (!hasJq()) return;
    init(document);
    var $ = window.jQuery;
    allSelects(document).forEach(function (el) {
      if (!$(el).data('select2')) return;
      var sig = optionSignature(el);
      var prevSig = lastOptionSignatures.get(el);
      lastOptionSignatures.set(el, sig);

      // Blazor replaces <option> nodes when the Unit changes. Select2 keeps the
      // old option cache, so rebuild it to show the options of the new unit.
      if (prevSig !== undefined && prevSig !== sig) {
        try { $(el).select2('destroy'); } catch (_) { }
        initOne(el);
        lastSelectValues.set(el, el.value);
        try { $(el).trigger('change.select2'); } catch (_) { }
        return;
      }

      // Only refresh Select2 when the underlying value changed.
      // Re-triggering on every mutation caused Blazor change handlers to fire
      // repeatedly and made pages blink.
      if (lastSelectValues.get(el) === el.value) return;
      lastSelectValues.set(el, el.value);
      try { $(el).trigger('change.select2'); } catch (_) { }
    });
  }

  // Focus the first invalid control after a failed save: scrolls it into view,
  // focuses inputs/textarea, and opens Select2 dropdowns with a red highlight.
  function focusField(id) {
    var el = document.getElementById(id);
    if (!el) return false;
    var $ = window.jQuery;
    if ($ && $(el).data('select2')) {
      scrollBox(el);
      var container = $(el).next('.select2-container').get(0);
      if (container) container.classList.add('ndr-invalid');
      try { $(el).select2('open'); } catch (_) { }
      if (container) {
        $(el).one('select2:close', function () { container.classList.remove('ndr-invalid'); });
      }
      return true;
    }

    var stopped = false, attempts = 0;
    var stop = function () { stopped = true; };
    var cleanup = function () {
      document.removeEventListener('mousedown', stop, true);
      document.removeEventListener('keydown', stop, true);
    };

    var paint = function (target) {
      target.classList.add('ndr-invalid');
      try { target.focus({ preventScroll: true }); } catch (_) { try { target.focus(); } catch (__) { } }
      var unmark = function () {
        target.classList.remove('ndr-invalid');
        target.removeEventListener('input', unmark);
        target.removeEventListener('change', unmark);
      };
      target.addEventListener('input', unmark);
      target.addEventListener('change', unmark);
    };

    document.addEventListener('mousedown', stop, true);
    document.addEventListener('keydown', stop, true);
    scrollBox(el);
    paint(el);

    // A Blazor re-render can replace the control right after the tab switch, which
    // silently drops focus. Keep re-applying until the user interacts or ~1s passes.
    var timer = setInterval(function () {
      attempts++;
      var target = document.getElementById(id);
      var active = document.activeElement;
      var userMovedOn = active && active !== document.body && active !== target;
      if (stopped || !target || userMovedOn || attempts > 10) {
        clearInterval(timer);
        cleanup();
        return;
      }
      if (active !== target) paint(target);
    }, 100);

    return true;
  }

  function scrollBox(el) {
    var box = el.closest('.col-lg-3,.col-lg-4,.col-lg-5,.col-lg-7,.col-lg-8,.col-md-2,.col-md-3,.col-md-4,.col-md-6,.col-md-8,.col-12,.col-md-12') || el.parentElement || el;
    try { box.scrollIntoView({ behavior: 'smooth', block: 'center' }); } catch (_) { }
  }

  window.otmsForm = { focus: focusField };

  var t = null;
  function schedule() { clearTimeout(t); t = setTimeout(refresh, 200); }

  function boot() {
    init(document);
    var obs = new MutationObserver(schedule);
    obs.observe(document.body, { childList: true, subtree: true });
  }

  if (document.readyState === 'loading') {
    document.addEventListener('DOMContentLoaded', boot);
  } else {
    boot();
  }

  // Blazor enhanced navigation / re-render hooks
  window.addEventListener('enhancedload', schedule);
  window.addEventListener('pageshow', schedule);
  document.addEventListener('blazor:enhancedload', schedule);

  window.otmsSelect2 = { init: init, refresh: refresh };
})();
