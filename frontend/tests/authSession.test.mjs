import { test, beforeEach } from "node:test";
import assert from "node:assert/strict";

import {
    saveSession,
    getToken,
    getCurrentUser,
    isAuthenticated,
    logout,
    logoutIfCurrentToken,
    subscribeSessionChanges,
} from "../src/services/authSession.js";

const storage = new Map();

Object.defineProperty(globalThis, "localStorage", {
    configurable: true,
    value: {
        getItem: key => storage.get(key) ?? null,
        setItem: (key, value) => storage.set(key, String(value)),
        removeItem: key => storage.delete(key),
    },
});

globalThis.window = new EventTarget();

beforeEach(() => {
    storage.clear();
});

function createUser() {
    return {
        id: 1,
        username: "test-user",
        role: "User",
        expiresAt: new Date(Date.now() + 60000).toISOString(),
    };
}

test("Valid session is authenticated", () => {
    saveSession("test-token", createUser());

    assert.equal(getToken(), "test-token");
    assert.equal(isAuthenticated(), true);
    assert.equal(getCurrentUser().id, 1);
});

test("Missing token rejects session", () => {
    assert.equal(isAuthenticated(), false);
    assert.equal(getCurrentUser(), null);
});

test("Expired session is rejected", () => {
    const user = {
        ...createUser(),
        expiresAt: new Date(Date.now() - 1000).toISOString(),
    };

    storage.set("inventory_token", "test-token");
    storage.set("inventory_user", JSON.stringify(user));

    assert.equal(isAuthenticated(), false);
});

test("Missing expiration is rejected", () => {
    assert.throws(() => {
        saveSession("test-token", {
            ...createUser(),
            expiresAt: null,
        });
    });
});

test("Invalid expiration is rejected", () => {
    assert.throws(() => {
        saveSession("test-token", {
            ...createUser(),
            expiresAt: "invalid-date",
        });
    });
});

test("Malformed stored user is rejected", () => {
    storage.set("inventory_token", "test-token");
    storage.set("inventory_user", "invalid-json");

    assert.equal(getCurrentUser(), null);
});

test("Logout clears session", () => {
    saveSession("test-token", createUser());
    logout();

    assert.equal(getToken(), null);
    assert.equal(getCurrentUser(), null);
    assert.equal(isAuthenticated(), false);
});

test("Session changes notify subscribers", () => {
    let notifications = 0;

    const unsubscribe = subscribeSessionChanges(() => {
        notifications++;
    });

    try {
        saveSession("test-token", createUser());
        logout();

        assert.equal(notifications, 2);

        logout();

        assert.equal(notifications, 2);
    } finally {
        unsubscribe();
    }
});

test("Unsubscribed listeners receive no notifications", () => {
    let notifications = 0;

    const unsubscribe = subscribeSessionChanges(() => {
        notifications++;
    });

    unsubscribe();

    saveSession("test-token", createUser());

    assert.equal(notifications, 0);
});

test("Rejected current token clears session", () => {
    saveSession("current-token", createUser());

    logoutIfCurrentToken("current-token");

    assert.equal(isAuthenticated(), false);
});

test("Rejected old token preserves new session", () => {
    saveSession("new-token", createUser());

    logoutIfCurrentToken("old-token");

    assert.equal(getToken(), "new-token");
    assert.equal(isAuthenticated(), true);
});
