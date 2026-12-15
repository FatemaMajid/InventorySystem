export function getRolePermissions(role, permissions) {
    if (!role?.permissionIds?.length) return [];
    return permissions
        .filter(permission => role.permissionIds.includes(permission.id))
        .map(permission => permission.code);
}

export function initialUserForm(user, roles = [], permissions = []) {
    const selectedRole = roles.find(
        role => role.name?.toLowerCase() === user?.role?.toLowerCase()
    );
    return {
        username: user?.username || "",
        password: "",
        role: user?.role || "",
        permissions: user?.permissions?.length > 0
            ? [...user.permissions]
            : getRolePermissions(selectedRole, permissions),
        isActive: user?.isActive ?? true,
    };
}
