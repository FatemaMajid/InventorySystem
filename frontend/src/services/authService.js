import apiClient from "./api/apiClient";
import { saveSession } from "./authSession";

export {
    getToken,
    getCurrentUser,
    isAuthenticated,
    logout,
} from "./authSession";

export async function login(username, password) {
    const response = await apiClient.post("/api/Auth/login", {
        username,
        password,
    });

    const token =
        response?.token ||
        response?.accessToken ||
        response?.access_token;

    if (!token) {
        throw new Error("Login succeeded but JWT token was not found.");
    }

    const user = {
        id: response?.userId ?? response?.id ?? null,
        username: response?.username ?? username,
        role: response?.role ?? "User",
        expiresAt: response?.expiresAt ?? null,
    };

    saveSession(token, user);

    return {
        ...response,
        token,
        user,
    };
}