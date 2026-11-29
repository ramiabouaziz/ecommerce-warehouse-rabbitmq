// Client-side validation for the warehouse forms.
// A form opts in with the attribute data-client-validate. The script reuses the browser's
// own rules (required, maxlength, pattern, min, max, type=email) and shows the message
// under the field, in the same <span> that ASP.NET uses for server errors.
// The server still checks everything again: this script only saves a round trip.
(function () {
    'use strict';

    function messageFor(field) {
        var v = field.validity;
        var label = (field.getAttribute('data-label') || field.name || 'This field');

        if (v.valueMissing) return label + ' is required.';
        if (v.typeMismatch) return 'Enter a valid email address.';
        if (v.tooLong) return label + ' can be at most ' + field.maxLength + ' characters.';
        if (v.rangeUnderflow) return label + ' must be at least ' + field.min + '.';
        if (v.rangeOverflow) return label + ' must be at most ' + field.max + '.';
        if (v.patternMismatch) return field.title || 'The format is not valid.';
        if (v.customError) return field.validationMessage;
        return 'The value is not valid.';
    }

    // Rule that HTML attributes cannot express: images must be a store asset path
    // or an HTTPS link (the same rule as ProductFormViewModel on the server).
    function checkImagePath(field) {
        if (!field.hasAttribute('data-image-path')) return;

        var value = field.value.trim();
        var ok = value === '' ||
            (value.indexOf('/assets/') === 0 && value.indexOf('..') === -1) ||
            value.toLowerCase().indexOf('https://') === 0;

        field.setCustomValidity(ok ? '' : 'Use a path that starts with /assets/ or an HTTPS link.');
    }

    function messageSpan(form, field) {
        if (!field.name) return null;
        return form.querySelector('[data-valmsg-for="' + field.name + '"]');
    }

    function showResult(form, field) {
        checkImagePath(field);

        var span = messageSpan(form, field);
        var valid = field.checkValidity();

        field.classList.toggle('is-invalid', !valid);

        if (span) {
            span.textContent = valid ? '' : messageFor(field);
            span.classList.toggle('field-validation-error', !valid);
        }

        return valid;
    }

    function fieldsOf(form) {
        return Array.prototype.filter.call(form.elements, function (el) {
            return el.name && !el.disabled && el.type !== 'hidden' &&
                el.type !== 'submit' && el.type !== 'button' && el.type !== 'checkbox';
        });
    }

    function setUp(form) {
        // Stop the browser's own pop-up bubbles so our messages are the only ones.
        form.setAttribute('novalidate', 'novalidate');

        form.addEventListener('submit', function (event) {
            var firstInvalid = null;

            fieldsOf(form).forEach(function (field) {
                if (!showResult(form, field) && !firstInvalid) firstInvalid = field;
            });

            if (firstInvalid) {
                event.preventDefault();
                firstInvalid.focus();
            }
        });

        // Re-check a field as soon as the user leaves it or fixes it.
        fieldsOf(form).forEach(function (field) {
            field.addEventListener('blur', function () { showResult(form, field); });
            field.addEventListener('input', function () {
                if (field.classList.contains('is-invalid')) showResult(form, field);
            });
        });
    }

    document.addEventListener('DOMContentLoaded', function () {
        Array.prototype.forEach.call(document.querySelectorAll('form[data-client-validate]'), setUp);
    });
})();
