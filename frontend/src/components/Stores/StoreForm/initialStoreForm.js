export function initialStoreForm(store) {
  return {
    storeCode: store?.storeCode ?? "",
    storeNameArabic: store?.storeNameArabic ?? "",
    storeNameEnglish: store?.storeNameEnglish ?? "",
    branchCode: store?.branchCode ?? "",
    isActive: store?.isActive !== false,
  };
}
