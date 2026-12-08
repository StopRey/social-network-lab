// Client-side part of [AgeRange] (Validation/AgeRangeAttribute.cs).
(function ($) {
    $.validator.addMethod("agerange", function (value, element, params) {
        if (!value) {
            return true;
        }

        const birth = new Date(value + "T00:00:00");
        if (isNaN(birth)) {
            return false;
        }

        const today = new Date();
        today.setHours(0, 0, 0, 0);
        if (birth > today) {
            return false;
        }

        let age = today.getFullYear() - birth.getFullYear();
        const birthdayThisYear = new Date(today.getFullYear(), birth.getMonth(), birth.getDate());
        if (birthdayThisYear > today) {
            age--;
        }

        return age >= params.min && age <= params.max;
    });

    $.validator.unobtrusive.adapters.add("agerange", ["min", "max"], function (options) {
        options.rules.agerange = { min: Number(options.params.min), max: Number(options.params.max) };
        options.messages.agerange = options.message;
    });
})(jQuery);
