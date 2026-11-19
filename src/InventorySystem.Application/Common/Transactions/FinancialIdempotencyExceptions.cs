namespace InventorySystem.Application.Common.Transactions;

public sealed class FinancialIdempotencyConflictException : Exception{}
public sealed class FinancialCommitIndeterminateException : Exception{
    public FinancialCommitIndeterminateException(){}
    public FinancialCommitIndeterminateException(Exception inner) : base("Financial commit outcome is indeterminate.", inner){}
}
