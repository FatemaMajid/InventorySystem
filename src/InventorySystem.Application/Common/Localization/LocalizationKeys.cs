namespace InventorySystem.Application.Common.Localization;

public static class LocalizationKeys
{
    // Common
    public static class Common
    {
        public const string NotFound = "Common.NotFound";
        public const string Invalid = "Common.Invalid";
        public const string Required = "Common.Required";
        public const string Created = "Common.Created";
        public const string Updated = "Common.Updated";
        public const string Deleted = "Common.Deleted";
        public const string ValidationFailed = "Common.ValidationFailed";
        public const string OperationFailed = "Common.OperationFailed";
        public const string Unauthorized = "Common.Unauthorized";
        public const string Forbidden = "Common.Forbidden";
        public const string Duplicate = "Common.Duplicate";
        public const string Success = "Common.Success";
    }

    // Authentication
    public static class Authentication
    {
        public const string InvalidCredentials = "Authentication.InvalidCredentials";
        public const string Unauthorized = "Authentication.Unauthorized";
        public const string LoginSuccess = "Authentication.LoginSuccess";
        public const string LogoutSuccess = "Authentication.LogoutSuccess";
        public const string UserNotFound = "Authentication.UserNotFound";
    }

    // Branch
    public static class Branch
    {
        public const string Required = "Branch.Required";
        public const string NotFound = "Branch.NotFound";
        public const string CodeExists = "Branch.CodeExists";
        public const string NameExists = "Branch.NameExists";
        public const string Created = "Branch.Created";
        public const string Updated = "Branch.Updated";
        public const string Deleted = "Branch.Deleted";
        public const string CannotDelete = "Branch.CannotDelete";

        public const string CodeRequired = "Branch.CodeRequired";
        public const string CodeMaxLength = "Branch.CodeMaxLength";
        public const string ArabicNameRequired = "Branch.ArabicNameRequired";
        public const string ArabicNameMaxLength = "Branch.ArabicNameMaxLength";
        public const string EnglishNameMaxLength = "Branch.EnglishNameMaxLength";
        public const string AddressMaxLength = "Branch.AddressMaxLength";
        public const string PhoneMaxLength = "Branch.PhoneMaxLength";
        public const string InvalidId = "Branch.InvalidId";
        public const string NotMatch = "Branch.NotMatch";
    }

    // Store
    public static class Store
    {
        public const string Required = "Store.Required";
        public const string NotFound = "Store.NotFound";
        public const string CodeExists = "Store.CodeExists";
        public const string NameExists = "Store.NameExists";
        public const string NotBelongToBranch = "Store.NotBelongToBranch";
        public const string Created = "Store.Created";
        public const string Updated = "Store.Updated";
        public const string Deleted = "Store.Deleted";
        public const string CannotDelete = "Store.CannotDelete";

        public const string CodeRequired = "Store.CodeRequired";
        public const string CodeMaxLength = "Store.CodeMaxLength";
        public const string ArabicNameRequired = "Store.ArabicNameRequired";
        public const string ArabicNameMaxLength = "Store.ArabicNameMaxLength";
        public const string EnglishNameMaxLength = "Store.EnglishNameMaxLength";
        public const string BranchCodeRequired = "Store.BranchCodeRequired";
        public const string BranchCodeMaxLength = "Store.BranchCodeMaxLength";
        public const string NotMatch = "Store.NotMatch";
    }

    // Category
    public static class Category
    {
        public const string Required = "Category.Required";
        public const string NotFound = "Category.NotFound";
        public const string CodeExists = "Category.CodeExists";
        public const string NameExists = "Category.NameExists";
        public const string Created = "Category.Created";
        public const string Updated = "Category.Updated";
        public const string Deleted = "Category.Deleted";
    }

    // Unit
    public static class Unit
    {
        public const string Required = "Unit.Required";
        public const string NotFound = "Unit.NotFound";
        public const string Unsupported = "Unit.Unsupported";
        public const string CodeExists = "Unit.CodeExists";
        public const string NameExists = "Unit.NameExists";
        public const string Created = "Unit.Created";
        public const string Updated = "Unit.Updated";
        public const string Deleted = "Unit.Deleted";
        public const string Piece = "Unit.Piece";
        public const string Dozen = "Unit.Dozen";
        public const string FirstUnitNotDefined = "Unit.FirstUnitNotDefined";
    }

    // Item
    public static class Item
    {
        public const string Required = "Item.Required";
        public const string NotFound = "Item.NotFound";
        public const string CodeRequired = "Item.CodeRequired";
        public const string CodeExists = "Item.CodeExists";
        public const string NameRequired = "Item.NameRequired";
        public const string Created = "Item.Created";
        public const string Updated = "Item.Updated";
        public const string Deleted = "Item.Deleted";
    }

    // Item Location
    public static class ItemLocation
    {
        public const string NotFound = "ItemLocation.NotFound";
        public const string AlreadyExists = "ItemLocation.AlreadyExists";
        public const string Created = "ItemLocation.Created";
        public const string Deleted = "ItemLocation.Deleted";
    }

    // Price
    public static class Price
    {
        public const string Required = "Price.Required";
        public const string Invalid = "Price.Invalid";
        public const string Negative = "Price.Negative";
        public const string Updated = "Price.Updated";
        public const string HistoryNotFound = "Price.HistoryNotFound";
    }

    // Inventory
    public static class Inventory
    {
        public const string SessionNotFound = "Inventory.SessionNotFound";
        public const string SessionExists = "Inventory.SessionExists";
        public const string SessionNumberRequired = "Inventory.SessionNumberRequired";
        public const string InvalidType = "Inventory.InvalidType";
        public const string InvalidDate = "Inventory.InvalidDate";
        public const string ImportSuccess = "Inventory.ImportSuccess";
        public const string ImportFailed = "Inventory.ImportFailed";
        public const string DetailNotFound = "Inventory.DetailNotFound";
        public const string NoData = "Inventory.NoData";
        public const string Increase = "Increase";
        public const string Decrease = "Decrease";
        public const string Match = "Match";
        public const string NewlyCounted = "NewlyCounted";
        public const string FullyDepleted = "FullyDepleted";
        public const string PriceChanged = "PriceChanged";
        public const string ItemExistsBeforeOnly = "Inventory.ItemExistsBeforeOnly";
        public const string ItemExistsAfterOnly = "Inventory.ItemExistsAfterOnly";
    }

    // Excel
    public static class Excel
    {
        public const string PreviewFileRequired = "Excel.PreviewFileRequired";
        public const string PreviewFileTooLarge = "Excel.PreviewFileTooLarge";
        public const string PreviewFileMustBeXlsx = "Excel.PreviewFileMustBeXlsx";
        public const string BeforeFileRequired = "Excel.BeforeFileRequired";
        public const string AfterFileRequired = "Excel.AfterFileRequired";
        public const string BeforeFileTooLarge = "Excel.BeforeFileTooLarge";
        public const string AfterFileTooLarge = "Excel.AfterFileTooLarge";
        public const string BeforeFileMustBeXlsx = "Excel.BeforeFileMustBeXlsx";
        public const string AfterFileMustBeXlsx = "Excel.AfterFileMustBeXlsx";
        public const string LegacyPreviewFileRequired = "Excel.LegacyPreviewFileRequired";
        public const string LegacyPreviewFileMustBeXlsx = "Excel.LegacyPreviewFileMustBeXlsx";
        public const string LegacyImportConfirmed = "Excel.LegacyImportConfirmed";
        public const string MissingColumns = "Excel.MissingColumns";
        public const string BeforeFile = "Excel.BeforeFile";
        public const string AfterFile = "Excel.AfterFile";
        public const string ItemCode = "Excel.ItemCode";
        public const string ItemName1 = "Excel.ItemName1";
        public const string Quantity = "Excel.Quantity";
        public const string Price = "Excel.Price";
        public const string EmptyFile = "EmptyExcelFile";
        public const string InvalidHeaders = "InvalidExcelHeaders";
        public const string NoWorksheet = "NoWorksheet";
        public const string InvalidFile = "Excel.InvalidFile";
        public const string ImportSuccess = "Excel.ImportSuccess";
        public const string ImportFailed = "Excel.ImportFailed";
        public const string UnsupportedFormat = "Excel.UnsupportedFormat";
        public const string ImportCompleted = "ImportCompleted";
        public const string InvalidExcelFile = "InvalidExcelFile";
        public const string InvalidLocationData = "InvalidLocationData";
        public const string BranchNotFound = "BranchNotFound";
        public const string StoreNotFound = "StoreNotFound";
    }

    // Reports
    public static class Report
    {
        public const string NoData = "Report.NoData";
        public const string GenerationFailed = "Report.GenerationFailed";
        public const string Generated = "Report.Generated";
    }

    public static class DashboardExport
    {
        public const string CategoryLocation = "DashboardExport.CategoryLocation";
        public const string ItemCount = "DashboardExport.ItemCount";
        public const string ConsumerPriceSumBefore = "DashboardExport.ConsumerPriceSumBefore";
        public const string ConsumerPriceSumAfter = "DashboardExport.ConsumerPriceSumAfter";
        public const string ValueIncrease = "DashboardExport.ValueIncrease";
        public const string ValueDecrease = "DashboardExport.ValueDecrease";
        public const string Indicator = "DashboardExport.Indicator";
        public const string IndicatorItemCount = "DashboardExport.IndicatorItemCount";
        public const string IncreasedItems = "DashboardExport.IncreasedItems";
        public const string DecreasedItems = "DashboardExport.DecreasedItems";
        public const string ConsumerPricesBeforeSum = "DashboardExport.ConsumerPricesBeforeSum";
        public const string ConsumerPricesAfterSum = "DashboardExport.ConsumerPricesAfterSum";
        public const string Title = "DashboardExport.Title";
        public const string Store = "DashboardExport.Store";
        public const string Match = "DashboardExport.Match";
        public const string Increase = "DashboardExport.Increase";
        public const string Decrease = "DashboardExport.Decrease";
        public const string NewlyCounted = "DashboardExport.NewlyCounted";
        public const string FullyDepleted = "DashboardExport.FullyDepleted";
        public const string PriceChanged = "DashboardExport.PriceChanged";
        public const string UnitNotDefined = "DashboardExport.UnitNotDefined";
        public const string Quantity = "DashboardExport.Quantity";
        public const string QuantityBefore = "DashboardExport.QuantityBefore";
        public const string QuantityAfter = "DashboardExport.QuantityAfter";
        public const string QuantityIncrease = "DashboardExport.QuantityIncrease";
        public const string QuantityDecrease = "DashboardExport.QuantityDecrease";
        public const string Financial = "DashboardExport.Financial";
        public const string ValueBefore = "DashboardExport.ValueBefore";
        public const string ValueAfter = "DashboardExport.ValueAfter";
        public const string Difference = "DashboardExport.Difference";
        public const string Statuses = "DashboardExport.Statuses";
        public const string Attention = "DashboardExport.Attention";
        public const string Total = "DashboardExport.Total";
        public const string TopDifferences = "DashboardExport.TopDifferences";
        public const string ItemCode = "DashboardExport.ItemCode";
        public const string StatusMatch = "DashboardExport.StatusMatch";
        public const string StatusNewlyCounted = "DashboardExport.StatusNewlyCounted";
        public const string StatusFullyDepleted = "DashboardExport.StatusFullyDepleted";
        public const string Completed = "DashboardExport.Completed";
        public const string InProgress = "DashboardExport.InProgress";
        public const string SemiAnnual = "DashboardExport.SemiAnnual";
        public const string Annual = "DashboardExport.Annual";
        public const string Doubled = "DashboardExport.Doubled";
        public const string DoubledNote = "DashboardExport.DoubledNote";
        public const string PotentialMatches = "DashboardExport.PotentialMatches";
        public const string PotentialNote = "DashboardExport.PotentialNote";
        public const string PairCount = "DashboardExport.PairCount";
        public const string Surplus = "DashboardExport.Surplus";
        public const string Deficit = "DashboardExport.Deficit";
        public const string ItemName2 = "DashboardExport.ItemName2";
        public const string Gap = "DashboardExport.Gap";
        public const string Unit = "DashboardExport.Unit";
        public const string Tolerance = "DashboardExport.Tolerance";
        public const string Executive = "DashboardExport.Executive";
        public const string Unmatched = "DashboardExport.Unmatched";
        public const string QuantityPercent = "DashboardExport.QuantityPercent";
        public const string PositiveValue = "DashboardExport.PositiveValue";
        public const string NegativeValue = "DashboardExport.NegativeValue";
        public const string TopPositive = "DashboardExport.TopPositive";
        public const string TopNegative = "DashboardExport.TopNegative";
        public const string TopQuantity = "DashboardExport.TopQuantity";
        public const string AttentionDetails = "DashboardExport.AttentionDetails";
        public const string BeforeQty = "DashboardExport.BeforeQty";
        public const string AfterQty = "DashboardExport.AfterQty";
        public const string BeforePrice = "DashboardExport.BeforePrice";
        public const string AfterPrice = "DashboardExport.AfterPrice";
        public const string Charts = "DashboardExport.Charts";
        public const string Analysis = "DashboardExport.Analysis";
        public const string ExecutiveText = "DashboardExport.ExecutiveText";
    }

    public static class ComparisonExport
    {
        public const string Branch = "ComparisonExport.Branch";
        public const string Store = "ComparisonExport.Store";
        public const string Date = "ComparisonExport.Date";
        public const string Generated = "ComparisonExport.Generated";
        public const string Type = "ComparisonExport.Type";
        public const string SemiAnnual = "ComparisonExport.SemiAnnual";
        public const string Annual = "ComparisonExport.Annual";
        public const string Increase = "ComparisonExport.Increase";
        public const string Decrease = "ComparisonExport.Decrease";
        public const string NoDifference = "ComparisonExport.NoDifference";
        public const string AfterOnly = "ComparisonExport.AfterOnly";
        public const string BeforeOnly = "ComparisonExport.BeforeOnly";
        public const string PriceChanged = "ComparisonExport.PriceChanged";
        public const string Offsetting = "ComparisonExport.Offsetting";
        public const string Doubled = "ComparisonExport.Doubled";
        public const string All = "ComparisonExport.All";
        public const string WithoutUnit = "ComparisonExport.WithoutUnit";
        public const string Total = "ComparisonExport.Total";
        public const string Session = "ComparisonExport.Session";
        public const string Search = "ComparisonExport.Search";
        public const string Count = "ComparisonExport.Count";
        public const string Page = "ComparisonExport.Page";
        public const string Match = "ComparisonExport.Match";
        public const string NewlyCounted = "ComparisonExport.NewlyCounted";
        public const string FullyDepleted = "ComparisonExport.FullyDepleted";
        public const string Title = "ComparisonExport.Title";
        public const string No = "ComparisonExport.No";
        public const string Code = "ComparisonExport.Code";
        public const string Name1 = "ComparisonExport.Name1";
        public const string Name2 = "ComparisonExport.Name2";
        public const string Category = "ComparisonExport.Category";
        public const string Unit = "ComparisonExport.Unit";
        public const string BeforeQty = "ComparisonExport.BeforeQty";
        public const string AfterQty = "ComparisonExport.AfterQty";
        public const string QtyDiff = "ComparisonExport.QtyDiff";
        public const string QtyPercent = "ComparisonExport.QtyPercent";
        public const string BeforePrice = "ComparisonExport.BeforePrice";
        public const string AfterPrice = "ComparisonExport.AfterPrice";
        public const string BeforeValue = "ComparisonExport.BeforeValue";
        public const string AfterValue = "ComparisonExport.AfterValue";
        public const string ValueDiff = "ComparisonExport.ValueDiff";
        public const string Status = "ComparisonExport.Status";
        public const string Description = "ComparisonExport.Description";
    }

    // Roles
    public static class Role
    {
        public const string Required = "Role.Required";
        public const string NotFound = "Role.NotFound";
        public const string NameExists = "Role.NameExists";
        public const string Created = "Role.Created";
        public const string Updated = "Role.Updated";
        public const string Deleted = "Role.Deleted";
    }

    // Permissions
    public static class Permission
    {
        public const string NotFound = "Permission.NotFound";
        public const string Denied = "Permission.Denied";
        public const string Created = "Permission.Created";
        public const string Updated = "Permission.Updated";
        public const string Deleted = "Permission.Deleted";
    }

    // Existing keys - kept for compatibility
    public const string ItemCodeRequired = "ItemCodeRequired";
    public const string DuplicateItemCode = "DuplicateItemCode";
    public const string ItemNameRequired = "ItemNameRequired";
    public const string ItemName2Required = "ItemName2Required";
    public const string QuantityRequired = "QuantityRequired";
    public const string NegativeQuantity = "NegativeQuantity";
    public const string PriceRequired = "PriceRequired";
    public const string NegativePrice = "NegativePrice";
    public const string EmptyExcelFile = "EmptyExcelFile";
    public const string InvalidExcelHeaders = "InvalidExcelHeaders";
    public const string NoWorksheet = "NoWorksheet";
    public const string Increase = "Increase";
    public const string Decrease = "Decrease";
    public const string Match = "Match";
    public const string NewlyCounted = "NewlyCounted";
    public const string FullyDepleted = "FullyDepleted";
    public const string PriceChanged = "PriceChanged";
    public const string BranchRequired = "BranchRequired";
    public const string MultipleBranches = "MultipleBranches";
    public const string StoreRequired = "StoreRequired";
    public const string MultipleStores = "MultipleStores";
}
