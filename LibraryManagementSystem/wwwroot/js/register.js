document.addEventListener("DOMContentLoaded", function () {

    const form = document.getElementById("registerForm");
    if (!form) return;

    const state = document.getElementById("State");
    const city = document.getElementById("City");

    const dob = document.getElementById("DateOfBirth");
    const password = document.getElementById("Password");
    const confirmPassword = document.getElementById("ConfirmPassword");

    const terms = document.getElementById("TermsAccepted");
    const termsError = document.getElementById("termsError");
    const registerButton =
        document.getElementById("registerButton") ||
        form.querySelector('button[type="submit"]');

    const isAdminCreateForm =
        form.getAttribute("action")?.toLowerCase().includes("createadmin") ||
        !document.getElementById("Role");

    const availabilityControllers = new Map();
    const availabilityTimers = new Map();

    const requiredFields = [
        "FirstName",
        "LastName",
        "DateOfBirth",
        "PhoneNumber",
        "Email",
        "Address",
        "State",
        "City",
        "Username",
        "Password",
        "ConfirmPassword"
    ];

    const availabilityFields = [
        "PhoneNumber",
        "Email",
        "Address",
        "Username"
    ];

    // TODAY'S DATE

    const today = new Date();

    const localToday = [
        today.getFullYear(),
        String(today.getMonth() + 1).padStart(2, "0"),
        String(today.getDate()).padStart(2, "0")
    ].join("-");

    if (dob) {
        dob.max = localToday;
    }

    // CALCULATE AGE

    function calculateAge(dateValue) {
        if (!dateValue) return 0;

        const birthDate = new Date(dateValue + "T00:00:00");
        const currentDate = new Date();

        let age = currentDate.getFullYear() - birthDate.getFullYear();

        const monthDifference =
            currentDate.getMonth() - birthDate.getMonth();

        if (
            monthDifference < 0 ||
            (monthDifference === 0 &&
                currentDate.getDate() < birthDate.getDate())
        ) {
            age--;
        }

        return age;
    }

    // LOAD CITIES FROM DATABASE ENDPOINT

    async function loadCities(selectedState, selectedCity = "") {
        if (!city) return;

        city.innerHTML = '<option value="">Select City</option>';
        city.value = "";
        city.disabled = true;

        if (!selectedState) {
            updateRegisterButton();
            return;
        }

        const url = `/Account/GetCities?stateName=${encodeURIComponent(selectedState)}`;

        try {
            const response = await fetch(url, {
                method: "GET",
                headers: { "Accept": "application/json" }
            });

            if (!response.ok) {
                updateRegisterButton();
                return;
            }

            const cities = await response.json();

            if (state.value !== selectedState) {
                return;
            }

            cities.forEach(function (cityName) {
                const option = document.createElement("option");
                option.value = cityName;
                option.textContent = cityName;

                if (cityName === selectedCity) {
                    option.selected = true;
                }

                city.appendChild(option);
            });

            city.disabled = false;
        } catch (error) {
            console.error("Failed to load cities.", error);
        }

        updateRegisterButton();
    }

    // INITIALIZE SAVED STATE / CITY ON LOAD

    const savedCity = city ? (city.dataset.selectedCity || city.dataset.selected || city.value || "") : "";

    if (state && city) {
        if (state.value && city.options.length <= 1) {
            loadCities(state.value, savedCity);
        } else if (state.value && savedCity) {
            city.value = savedCity;
            city.disabled = false;
        }

        state.addEventListener("change", function () {
            clearError("State");
            clearError("City");
            loadCities(state.value, "");
        });

        city.addEventListener("change", function () {
            clearError("City");
            if (city.dataset.touched === "true") {
                validateField(city, true);
            }
            updateRegisterButton();
        });
    }

    // SHOW AND HIDE PASSWORD

    document.querySelectorAll(".toggle-password").forEach(function (button) {

        button.addEventListener("click", function () {

            const target = document.getElementById(button.dataset.target);
            const icon = button.querySelector("i");
            if (!target || !icon) return;

            if (target.type === "password") {

                target.type = "text";

                icon.classList.replace("bi-eye", "bi-eye-slash");

                button.setAttribute("aria-label", "Hide password");
                button.setAttribute("aria-pressed", "true");

            } else {

                target.type = "password";

                icon.classList.replace("bi-eye-slash", "bi-eye");

                button.setAttribute("aria-label", "Show password");
                button.setAttribute("aria-pressed", "false");
            }
        });
    });

    // ERROR DISPLAY

    function showError(fieldName, message) {

        const field = document.getElementById(fieldName);

        const error = document.querySelector(
            '[data-valmsg-for="' + fieldName + '"]'
        );

        if (error) {
            error.textContent = message;
        }

        if (field) {
            field.classList.add("input-validation-error");
        }
    }

    function clearError(fieldName) {

        const field = document.getElementById(fieldName);

        const error = document.querySelector(
            '[data-valmsg-for="' + fieldName + '"]'
        );

        if (error) {
            error.textContent = "";
        }

        if (field) {
            field.classList.remove("input-validation-error");
        }
    }

    // GET VALIDATION MESSAGE

    function getFieldError(field) {

        if (!field) {
            return "This field is required.";
        }

        const name = field.id;
        const value = field.value.trim();

        if (!value) {
            return "This field is required.";
        }

        // DATE OF BIRTH

        if (name === "DateOfBirth") {

            if (value > localToday) {
                return "Date of birth cannot be in the future.";
            }

            if (calculateAge(value) < 18) {
                return "You must be at least 18 years old.";
            }
        }

        // PHONE NUMBER

        if (name === "PhoneNumber") {

            if (!/^[6-9]\d{9}$/.test(value)) {
                return "Enter a valid 10-digit phone number.";
            }
        }

        // EMAIL

        if (name === "Email") {

            if (!/^[^\s@]+@[^\s@]+\.[^\s@]+$/.test(value)) {
                return "Enter a valid email address.";
            }
        }

        // USERNAME

        if (name === "Username") {

            if (value.length < 4) {
                return "Username must contain at least 4 characters.";
            }
        }

        // PASSWORD

        if (name === "Password") {

            const strongPassword =
                /^(?=.*[a-z])(?=.*[A-Z])(?=.*\d)(?=.*[^A-Za-z0-9]).{8,}$/;

            if (!strongPassword.test(value)) {
                return "Use 8+ characters with uppercase, lowercase, number and special character.";
            }
        }

        // CONFIRM PASSWORD

        if (name === "ConfirmPassword") {

            if (value !== password.value) {
                return "Passwords do not match.";
            }
        }

        return "";
    }

    // VALIDATE AND DISPLAY ONE FIELD

    function validateField(field, displayError = true) {

        if (!field) return false;

        const errorMessage = getFieldError(field);

        if (displayError) {

            if (errorMessage) {
                showError(field.id, errorMessage);
            } else {
                clearError(field.id);
            }
        }

        return errorMessage === "";
    }

    // CHECK FIELD AVAILABILITY

    async function checkFieldAvailability(field) {
        if (!field || !availabilityFields.includes(field.name) || !field.value.trim()) {
            return;
        }

        const localValue = field.value.trim();
        const url = `/Account/CheckField?fieldName=${encodeURIComponent(field.name)}&value=${encodeURIComponent(localValue)}`;

        const previousController = availabilityControllers.get(field.name);
        if (previousController) {
            previousController.abort();
        }

        const controller = new AbortController();
        availabilityControllers.set(field.name, controller);

        try {
            const response = await fetch(url, {
                method: "GET",
                headers: { "Accept": "application/json" },
                signal: controller.signal
            });

            if (!response.ok || field.value.trim() !== localValue) {
                return;
            }

            const result = await response.json();
            const validationName = field.id;

            if (result.exists) {
                showError(
                    validationName,
                    `${field.getAttribute("data-field-name") || field.name} already exists.`
                );
                field.dataset.databaseInvalid = "true";
            } else {
                field.dataset.databaseInvalid = "false";
                validateField(field, true);
            }

            updateRegisterButton();
        } catch (error) {
            if (error.name !== "AbortError") {
                console.error("Field availability check failed.", error);
            }
        }
    }

    // VALIDATE GENDER

    function validateGender(displayError = true) {

        const selectedGender = document.querySelector(
            'input[name="Gender"]:checked'
        );

        const error = document.querySelector(
            '[data-valmsg-for="Gender"]'
        );

        if (!selectedGender) {

            if (displayError && error) {
                error.textContent = "Please select gender.";
            }

            return false;
        }

        if (displayError && error) {
            error.textContent = "";
        }

        return true;
    }

    // VALIDATE ROLE

    function validateRole() {
        if (isAdminCreateForm) {
            return true;
        }

        const role = document.getElementById("Role");
        return !role || role.value === "Student" || role.value === "Admin";
    }

    // VALIDATE TERMS (OPTIONAL ON CREATE ADMIN)

    function validateTerms(displayError = false) {
        if (!terms) {
            return true;
        }

        if (terms.checked) {
            if (displayError && termsError) termsError.textContent = "";
            return true;
        }

        if (displayError && termsError) {
            termsError.textContent = "Please agree to the Terms and Conditions.";
        }

        return false;
    }

    // CHECK ALL FIELDS AND UPDATE BUTTON

    function updateRegisterButton() {

        let allFieldsValid = true;

        requiredFields.forEach(function (fieldName) {

            const field = document.getElementById(fieldName);

            if (!field ||
                !validateField(field, false) ||
                field.dataset.databaseInvalid === "true") {
                allFieldsValid = false;
            }
        });

        const genderValid = validateGender(false);
        const roleValid = validateRole();
        const termsValid = validateTerms(false);

        const isFormValid =
            allFieldsValid &&
            genderValid &&
            roleValid &&
            termsValid;

        if (registerButton) {
            registerButton.disabled = !isFormValid;
        }

        return isFormValid;
    }

    // INPUT EVENTS

    requiredFields.forEach(function (fieldName) {

        const field = document.getElementById(fieldName);

        if (!field) return;

        field.addEventListener("input", function () {

            field.dataset.databaseInvalid = "false";

            if (field.dataset.touched === "true") {
                validateField(field, true);
            }

            if (fieldName === "Password" &&
                confirmPassword &&
                confirmPassword.dataset.touched === "true") {

                validateField(confirmPassword, true);
            }

            if (availabilityFields.includes(field.name)) {
                clearTimeout(availabilityTimers.get(field.name));
                const timer = setTimeout(function () {
                    checkFieldAvailability(field);
                }, 400);
                availabilityTimers.set(field.name, timer);
            }

            updateRegisterButton();
        });

        field.addEventListener("change", function () {

            if (field.dataset.touched === "true") {
                validateField(field, true);
            }

            updateRegisterButton();
        });

        field.addEventListener("blur", function () {

            field.dataset.touched = "true";

            validateField(field, true);
            if (availabilityFields.includes(field.name)) {
                checkFieldAvailability(field);
            }

            updateRegisterButton();
        });
    });

    // GENDER EVENTS

    document.querySelectorAll('input[name="Gender"]').forEach(function (input) {

        input.addEventListener("change", function () {

            validateGender(true);
            updateRegisterButton();
        });
    });

    // TERMS CHECKBOX

    if (terms) {
        terms.addEventListener("change", function () {
            validateTerms(true);
            updateRegisterButton();
        });
    }

    // FORM SUBMISSION

    form.addEventListener("submit", function (event) {

        let isValid = true;

        requiredFields.forEach(function (fieldName) {

            const field = document.getElementById(fieldName);

            if (field) {
                field.dataset.touched = "true";
            }

            if (!validateField(field, true)) {
                isValid = false;
            }
        });

        if (!validateGender(true)) {
            isValid = false;
        }

        if (!validateRole()) {
            isValid = false;
        }

        if (!validateTerms(true)) {
            isValid = false;
        }

        updateRegisterButton();

        if (!isValid) {
            event.preventDefault();

            const firstInvalid = form.querySelector(
                ".input-validation-error"
            );

            if (firstInvalid) {
                firstInvalid.focus();
            } else if (terms && !terms.checked) {
                terms.focus();
            }
            return;
        }

        if (city) {
            city.disabled = false;
        }
    });

    // INITIAL BUTTON STATE

    updateRegisterButton();

});