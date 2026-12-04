document.addEventListener("DOMContentLoaded", function () {

    const serviceSelect =
        document.getElementById("serviceSelect");

    const veterinarianSelect =
        document.getElementById("veterinarianSelect");

    const appointmentDateInput =
        document.getElementById("appointmentDateInput");

    const startTimeInput =
        document.getElementById("startTimeInput");

    const serviceInformation =
        document.getElementById("serviceInformation");

    const servicePrice =
        document.getElementById("servicePrice");

    const serviceDuration =
        document.getElementById("serviceDuration");

    const estimatedEndTime =
        document.getElementById("estimatedEndTime");

    const veterinarianMessage =
        document.getElementById("veterinarianMessage");

    const availableSlotsMessage =
        document.getElementById("availableSlotsMessage");

    const availableSlotsContainer =
        document.getElementById("availableSlotsContainer");

    if (!serviceSelect ||
        !veterinarianSelect ||
        !appointmentDateInput ||
        !startTimeInput ||
        !availableSlotsContainer ||
        !availableSlotsMessage) {
        return;
    }

    let durationInMinutes = 0;
    let requestVersion = 0;
    let slotsRequestVersion = 0;

    // Calculate estimated appointment end time
    function calculateEndTime() {

        estimatedEndTime.textContent = "-";

        if (!startTimeInput.value ||
            durationInMinutes <= 0) {
            return;
        }

        const [hours, minutes] =
            startTimeInput.value.split(":").map(Number);

        const totalMinutes =
            hours * 60 + minutes + durationInMinutes;

        if (totalMinutes >= 1440) {

            estimatedEndTime.textContent =
                "Next day - Invalid";

            return;
        }

        const endHours =
            Math.floor(totalMinutes / 60);

        const endMinutes =
            totalMinutes % 60;

        estimatedEndTime.textContent =
            String(endHours).padStart(2, "0") +
            ":" +
            String(endMinutes).padStart(2, "0");
    }

    // Highlight selected time slot
    function highlightSelectedSlot() {

        const buttons =
            availableSlotsContainer.querySelectorAll("button");

        buttons.forEach(function (button) {

            const selected =
                button.dataset.time ===
                startTimeInput.value.substring(0, 5);

            button.classList.toggle(
                "btn-primary",
                selected
            );

            button.classList.toggle(
                "btn-outline-primary",
                !selected
            );

            button.setAttribute(
                "aria-pressed",
                String(selected)
            );
        });
    }

    // Clear available slots
    function clearAvailableSlots(message) {

        slotsRequestVersion++;

        availableSlotsContainer.replaceChildren();

        availableSlotsMessage.textContent = message;
    }

    // Load available time slots from REST API
    async function loadAvailableSlots() {

        const currentVersion = ++slotsRequestVersion;

        availableSlotsContainer.replaceChildren();

        const serviceId = serviceSelect.value;

        const veterinarianId =
            veterinarianSelect.value;

        const date = appointmentDateInput.value;

        if (!serviceId ||
            serviceId === "0" ||
            !veterinarianId ||
            veterinarianId === "0" ||
            !date) {

            availableSlotsMessage.textContent =
                "Select a service, veterinarian and date.";

            return;
        }

        availableSlotsMessage.textContent =
            "Loading available time slots...";

        try {

            const parameters = new URLSearchParams({
                veterinarianId: veterinarianId,
                serviceId: serviceId,
                date: date
            });

            const url =
                serviceSelect.dataset.slotsUrl +
                "?" +
                parameters.toString();

            const response = await fetch(url, {
                cache: "no-store"
            });

            const result = await response.json();

            if (currentVersion !== slotsRequestVersion) {
                return;
            }

            if (!response.ok || !result.success) {

                availableSlotsMessage.textContent =
                    result.message ||
                    "Unable to load available time slots.";

                return;
            }

            if (!result.slots ||
                result.slots.length === 0) {

                availableSlotsMessage.textContent =
                    "No available time slots for this date.";

                return;
            }

            availableSlotsMessage.textContent =
                result.slots.length +
                " available time slots. Select a start time.";

            result.slots.forEach(function (slot) {

                const time =
                    slot.startTime.substring(11, 16);

                const endTime =
                    slot.endTime.substring(11, 16);

                const button =
                    document.createElement("button");

                button.type = "button";

                button.className =
                    "btn btn-outline-primary btn-sm";

                button.textContent = time;

                button.dataset.time = time;

                button.title =
                    time + " - " + endTime;

                button.setAttribute(
                    "aria-pressed",
                    "false"
                );

                button.addEventListener(
                    "click",
                    function () {

                        startTimeInput.value = time;

                        startTimeInput.dispatchEvent(
                            new Event("input", {
                                bubbles: true
                            })
                        );

                        startTimeInput.dispatchEvent(
                            new Event("change", {
                                bubbles: true
                            })
                        );
                    }
                );

                availableSlotsContainer.appendChild(
                    button
                );
            });

            highlightSelectedSlot();

        } catch (error) {

            if (currentVersion !== slotsRequestVersion) {
                return;
            }

            availableSlotsMessage.textContent =
                "Unable to load time slots. Please try again.";

            console.error(error);
        }
    }

    // Load selected service and eligible veterinarians
    async function loadServiceInformation(
        preserveSelection = false) {

        const currentVersion = ++requestVersion;

        const serviceId = serviceSelect.value;

        const previousVeterinarianId =
            preserveSelection
                ? veterinarianSelect.value
                : "";

        durationInMinutes = 0;

        serviceInformation.classList.add("d-none");

        clearAvailableSlots(
            "Select a service, veterinarian and date."
        );

        veterinarianSelect.replaceChildren(
            new Option("Select veterinarian", "")
        );

        veterinarianSelect.disabled = true;

        veterinarianMessage.textContent = "";

        if (!serviceId || serviceId === "0") {
            return;
        }

        veterinarianMessage.textContent =
            "Loading veterinarians...";

        try {

            const detailsUrl =
                serviceSelect.dataset.detailsUrl +
                "?serviceId=" +
                encodeURIComponent(serviceId);

            const veterinariansUrl =
                serviceSelect.dataset.veterinariansUrl +
                "?serviceId=" +
                encodeURIComponent(serviceId);

            const [detailsResponse, vetsResponse] =
                await Promise.all([
                    fetch(detailsUrl),
                    fetch(veterinariansUrl)
                ]);

            if (!detailsResponse.ok || !vetsResponse.ok) {

                throw new Error(
                    "Unable to load service information."
                );
            }

            const service =
                await detailsResponse.json();

            const veterinarians =
                await vetsResponse.json();

            if (currentVersion !== requestVersion) {
                return;
            }

            durationInMinutes =
                service.durationInMinutes;

            servicePrice.textContent =
                Number(service.price).toLocaleString(
                    "tr-TR",
                    {
                        minimumFractionDigits: 2,
                        maximumFractionDigits: 2
                    }
                ) + " TL";

            serviceDuration.textContent =
                durationInMinutes + " minutes";

            serviceInformation.classList.remove("d-none");

            calculateEndTime();

            if (veterinarians.length === 0) {

                veterinarianMessage.textContent =
                    "No veterinarians provide this service.";

                return;
            }

            veterinarians.forEach(function (vet) {

                const option = new Option(
                    vet.name + " - " + vet.specialization,
                    vet.id
                );

                veterinarianSelect.add(option);
            });

            veterinarianSelect.disabled = false;

            veterinarianMessage.textContent = "";

            if (previousVeterinarianId) {

                veterinarianSelect.value =
                    previousVeterinarianId;
            }

            await loadAvailableSlots();

        } catch (error) {

            if (currentVersion !== requestVersion) {
                return;
            }

            veterinarianMessage.textContent =
                "Unable to load information. Please try again.";

            console.error(error);
        }
    }

    // Service selection changed
    serviceSelect.addEventListener("change", function () {

        startTimeInput.value = "";

        loadServiceInformation(false);
    });

    // Veterinarian selection changed
    veterinarianSelect.addEventListener(
        "change",
        function () {

            startTimeInput.value = "";

            calculateEndTime();

            loadAvailableSlots();
        }
    );

    // Appointment date changed
    appointmentDateInput.addEventListener(
        "change",
        function () {

            startTimeInput.value = "";

            calculateEndTime();

            loadAvailableSlots();
        }
    );

    // Start time changed
    startTimeInput.addEventListener(
        "input",
        function () {

            calculateEndTime();

            highlightSelectedSlot();
        }
    );

    // Initial loading (Create and Edit)
    loadServiceInformation(true);
});