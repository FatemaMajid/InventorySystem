import { useCallback, useEffect, useState } from "react";

import {
    getCurrentUser,
    login,
    logout as logoutService,
} from "../services/authService";

import {
    subscribeSessionChanges,
} from "../services/authSession";

import { AuthContext } from "./AuthContextValue";

export function AuthProvider({ children }) {
    const [user, setUser] = useState(getCurrentUser);
    const [loading, setLoading] = useState(false);

    const authenticated = Boolean(user);

    const syncSession = useCallback(() => {
        const currentUser = getCurrentUser();

        if (!currentUser) {
            logoutService();
        }

        setUser(currentUser);
    }, []);

    const signIn = useCallback(async (username, password) => {
        setLoading(true);

        try {
            const response = await login(username, password);

            setUser(response.user);

            return response;
        } finally {
            setLoading(false);
        }
    }, []);

    const signOut = useCallback(() => {
        logoutService();
        setUser(null);
    }, []);

    useEffect(() => {
        const unsubscribe =
            subscribeSessionChanges(syncSession);

        window.addEventListener("focus", syncSession);

        function handleVisibilityChange() {
            if (document.visibilityState === "visible") {
                syncSession();
            }
        }

        document.addEventListener(
            "visibilitychange",
            handleVisibilityChange
        );

        return () => {
            unsubscribe();

            window.removeEventListener("focus", syncSession);

            document.removeEventListener(
                "visibilitychange",
                handleVisibilityChange
            );
        };
    }, [syncSession]);

    useEffect(() => {
        const remaining = user
            ? Date.parse(user.expiresAt) - Date.now()
            : 0;

        const timer = window.setTimeout(
            syncSession,
            Math.min(
                Math.max(0, remaining),
                2147483647
            )
        );

        return () => window.clearTimeout(timer);
    }, [user, syncSession]);

    const value = {
        user,
        authenticated,
        loading,
        signIn,
        signOut,
    };

    return (
        <AuthContext.Provider value={value}>
            {children}
        </AuthContext.Provider>
    );
}