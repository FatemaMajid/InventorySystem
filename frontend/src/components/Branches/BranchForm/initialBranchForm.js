export function initialBranchForm(branch) {
  return {
    branchCode: branch?.branchCode || "",
    branchNameArabic: branch?.branchNameArabic || "",
    branchNameEnglish: branch?.branchNameEnglish || "",
    address: branch?.address || "",
    phone: branch?.phone || "",
    isActive: branch?.isActive ?? true,
  };
}
