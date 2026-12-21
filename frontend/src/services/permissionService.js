import { getToken } from "./authService";

const ROLE_CLAIM =
    "http://schemas.microsoft.com/ws/2008/06/identity/claims/role";

function getTokenPayload() {
    const token = getToken();

    if (!token) {
        return null;
    }

    try {
        const encoded = token.split(".")[1]
            .replace(/-/g, "+")
            .replace(/_/g, "/");

        const padded = encoded.padEnd(
            Math.ceil(encoded.length / 4) * 4,
            "="
        );

        const bytes = Uint8Array.from(
            atob(padded),
            character => character.charCodeAt(0)
        );

        const payload = JSON.parse(
            new TextDecoder().decode(bytes)
        );

        if (
            typeof payload.exp !== "number" ||
            payload.exp * 1000 <= Date.now()
        ) {
            return null;
        }

        return payload;
    } catch {
        return null;
    }
}

function normalizeClaims(value) {
    if (!value) {
        return [];
    }

    return Array.isArray(value)
        ? value
        : [value];
}

function getPermissions(payload) {
    return normalizeClaims(payload?.permission);
}

function getRoles(payload) {
    return [
        ...normalizeClaims(payload?.role),
        ...normalizeClaims(payload?.[ROLE_CLAIM]),
    ];
}

export function hasPermission(permission) {
    if (!permission) {
        return true;
    }

    const payload = getTokenPayload();

    if (!payload) {
        return false;
    }

    const isManager = getRoles(payload).some(
        role => String(role).toLowerCase() === "manager"
    );

    if (isManager) {
        return true;
    }

    return getPermissions(payload).some(
        userPermission =>
            String(userPermission).toLowerCase() ===
            String(permission).toLowerCase()
    );
}

export function hasAnyPermission(permissions = []) {
    return permissions.some(
        permission => hasPermission(permission)
    );
}
