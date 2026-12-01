document.addEventListener("DOMContentLoaded", function () {

    const serviceSelect =
        document.getElementById("serviceSelect");

    const veterinarianSelect =
        document.getElementById("veterinarianSelect");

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

    if (!serviceSelect || !veterinarianSelect) {
        return;
    }

    let durationInMinutes = 0;
    let requestVersion = 0;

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
                    "Unable to load service information.");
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

        } catch (error) {

            if (currentVersion !== requestVersion) {
                return;
            }

            veterinarianMessage.textContent =
                "Unable to load information. Please try again.";

            console.error(error);
        }
    }

    serviceSelect.addEventListener("change", function () {

        loadServiceInformation(false);
    });

    startTimeInput.addEventListener(
        "input",
        calculateEndTime
    );

    loadServiceInformation(true);
});