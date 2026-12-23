
document.addEventListener("DOMContentLoaded", function () {

    // GET HTML ELEMENTS

    const form = document.getElementById("loginForm");

    const username = document.getElementById("Username");

    const password = document.getElementById("Password");

    const togglePassword = document.getElementById("togglePassword");


    // CHECK ELEMENTS EXIST

    if (!form || !username || !password || !togglePassword) {
        return;
    }


    // GET VALIDATION MESSAGE ELEMENTS

    const usernameError = document.querySelector(
        '[data-valmsg-for="Username"]'
    );

    const passwordError = document.querySelector(
        '[data-valmsg-for="Password"]'
    );


    // VALIDATE USERNAME

    function validateUsername() {

        if (username.value.trim() === "") {

            username.classList.add("input-validation-error");

            if (usernameError) {
                usernameError.textContent = "Username is required.";
            }

            return false;
        }

        username.classList.remove("input-validation-error");

        if (usernameError) {
            usernameError.textContent = "";
        }

        return true;
    }


    // VALIDATE PASSWORD

    function validatePassword() {

        if (password.value.trim() === "") {

            password.classList.add("input-validation-error");

            if (passwordError) {
                passwordError.textContent = "Password is required.";
            }

            return false;
        }

        password.classList.remove("input-validation-error");

        if (passwordError) {
            passwordError.textContent = "";
        }

        return true;
    }


    // VALIDATE WHEN USER LEAVES INPUT

    username.addEventListener("blur", function () {
        validateUsername();
    });

    password.addEventListener("blur", function () {
        validatePassword();
    });


    // REMOVE ERROR WHEN USER STARTS CORRECTING INPUT

    username.addEventListener("input", function () {

        if (username.value.trim() !== "") {

            username.classList.remove("input-validation-error");

            if (usernameError) {
                usernameError.textContent = "";
            }
        }
    });


    password.addEventListener("input", function () {

        if (password.value.trim() !== "") {

            password.classList.remove("input-validation-error");

            if (passwordError) {
                passwordError.textContent = "";
            }
        }
    });


    // SHOW / HIDE PASSWORD

    togglePassword.addEventListener("click", function () {

        const icon = togglePassword.querySelector("i");

        if (password.type === "password") {

            password.type = "text";

            icon.classList.remove("bi-eye");
            icon.classList.add("bi-eye-slash");

            togglePassword.setAttribute(
                "aria-label",
                "Hide password"
            );

            togglePassword.setAttribute("aria-pressed", "true");

        } else {

            password.type = "password";

            icon.classList.remove("bi-eye-slash");
            icon.classList.add("bi-eye");

            togglePassword.setAttribute(
                "aria-label",
                "Show password"
            );

            togglePassword.setAttribute("aria-pressed", "false");
        }
    });


    // FORM SUBMISSION VALIDATION

    form. addEventListener("submit", function (event) {

        const usernameValid = validateUsername();

        const passwordValid = validatePassword();

        if (!usernameValid || !passwordValid) {

            event.preventDefault();

            if (!usernameValid) {
                username.focus();
            } else if (!passwordValid) {
                password.focus();
            }
        }
    });

});
