
const loginForm = document.getElementById("loginForm");
const loginMessage = document.getElementById("loginMessage");
const loginButton = document.getElementById("loginButton");

if (new URLSearchParams(window.location.search).has("expired")) {
    loginMessage.textContent = "Your session has expired. Please log in again.";
}

loginForm.addEventListener("submit", async function (event) {

    event.preventDefault();

    loginMessage.textContent = "";

    const username = document.getElementById("username").value.trim();
    const password = document.getElementById("password").value;

    loginButton.disabled = true;
    loginButton.textContent = "Signing in...";

    try {

        const result = await apiRequest(
            "/admin/login",
            "POST",
            {
                username: username,
                password: password
            }
        );

        if (!result || !result.accessToken) {
            throw new Error("Invalid server response.");
        }

        sessionStorage.setItem(
            "accessToken",
            result.accessToken
        );

        window.location.replace("dashboard.html");

    } catch (error) {

        loginMessage.textContent = error.message;

    } finally {

        loginButton.disabled = false;
        loginButton.textContent = "Sign In";

    }

});
