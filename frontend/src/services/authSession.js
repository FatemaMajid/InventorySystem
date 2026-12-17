const TOKEN_KEY = "inventory_token";
const USER_KEY = "inventory_user";
const SESSION_EVENT = "inventory:session-changed";

function hasValidExpiration(user) {
    const expiresAt = Date.parse(user?.expiresAt);

    return Number.isFinite(expiresAt)
        && expiresAt > Date.now();
}

function notifySessionChange() {
    window.dispatchEvent(new Event(SESSION_EVENT));
}

export function getToken() {
    return localStorage.getItem(TOKEN_KEY);
}

export function getCurrentUser() {
    const storedUser = localStorage.getItem(USER_KEY);

    if (!getToken() || !storedUser) {
        return null;
    }

    try {
        const user = JSON.parse(storedUser);

        return hasValidExpiration(user)
            ? user
            : null;
    } catch {
        return null;
    }
}

export function isAuthenticated() {
    return Boolean(getCurrentUser());
}

export function saveSession(token, user) {
    if (!token || !hasValidExpiration(user)) {
        throw new Error("Invalid authentication session.");
    }

    localStorage.setItem(TOKEN_KEY, token);
    localStorage.setItem(USER_KEY, JSON.stringify(user));

    notifySessionChange();
}

export function logout() {
    const hasSession =
        localStorage.getItem(TOKEN_KEY) !== null
        || localStorage.getItem(USER_KEY) !== null;

    localStorage.removeItem(TOKEN_KEY);
    localStorage.removeItem(USER_KEY);

    if (hasSession) {
        notifySessionChange();
    }
}

export function subscribeSessionChanges(listener) {
    function handleStorage(event) {
        if (
            event.key === TOKEN_KEY
            || event.key === USER_KEY
            || event.key === null
        ) {
            listener();
        }
    }

    window.addEventListener(SESSION_EVENT, listener);
    window.addEventListener("storage", handleStorage);

    return () => {
        window.removeEventListener(SESSION_EVENT, listener);
        window.removeEventListener("storage", handleStorage);
    };
}
export function logoutIfCurrentToken(token) {
    if (token && token === getToken()) {
        logout();
    }
}