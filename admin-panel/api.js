
// Served by the Docker "web" service: same origin, so a relative path is enough.
// Opened with VS Code Live Server (port 5500): call the local API directly.
const API_BASE_URL = window.location.port === "5500"
    ? "http://localhost:8080/api/v1"
    : "/api/v1";

async function apiRequest(
    endpoint,
    method = "GET",
    body = null,
    requiresAuth = false
) {
    const headers = {
        "Accept": "application/json"
    };

    if (body !== null) {
        headers["Content-Type"] = "application/json";
    }

    if (requiresAuth) {
        const token = sessionStorage.getItem("accessToken");

        if (!token) {
            window.location.replace("index.html");
            throw new Error("Please log in first.");
        }

        headers["Authorization"] = `Bearer ${token}`;
    }

    const options = {
        method: method,
        headers: headers
    };

    if (body !== null) {
        options.body = JSON.stringify(body);
    }

    let response;

    try {
        response = await fetch(
            API_BASE_URL + endpoint,
            options
        );
    } catch {
        throw new Error(
            "Cannot connect to the server. Please try again."
        );
    }

    if (response.status === 401 && requiresAuth) {
        sessionStorage.removeItem("accessToken");
        window.location.replace("index.html?expired=1");
        throw new Error("Session expired. Please log in again.");
    }

    const text = await response.text();

    let data = null;

    if (text) {
        try {
            data = JSON.parse(text);
        } catch {
            data = text;
        }
    }

    if (!response.ok) {
        const message =
            data?.error?.message ||
            data?.message ||
            data?.title ||
            `Request failed (${response.status}).`;

        throw new Error(message);
    }

    return data;
}
