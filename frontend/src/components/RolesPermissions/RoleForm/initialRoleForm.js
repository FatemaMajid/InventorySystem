export function initialRoleForm(role) {
  return {
    name: role?.name || "",
    description: role?.description || "",
    permissionIds: [...(role?.permissionIds || [])],
  };
}
