document.addEventListener("DOMContentLoaded", function () {

    const forms = document.querySelectorAll(".availability-form");

    forms.forEach(function (form) {

        const start = form.querySelector(".availability-start");
        const end = form.querySelector(".availability-end");
        const error = form.querySelector(".availability-time-error");

        function validateTime() {

            error.textContent = "";
            end.classList.remove("is-invalid");

            if (!start.value ||
                !end.value ||
                start.value >= end.value) {

                error.textContent =
                    "End time must be later than start time.";

                end.classList.add("is-invalid");

                return false;
            }

            return true;
        }

        start.addEventListener("change", validateTime);
        end.addEventListener("change", validateTime);

        form.addEventListener("submit", function (event) {

            if (!validateTime()) {
                event.preventDefault();
            }

        });

    });

});