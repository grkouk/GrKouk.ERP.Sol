using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using GrKouk.Erp.Domain.CashFlow;
using GrKouk.Web.ERP.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.ERP.Pages.MainEntities.CashFlowAccounts
{
    /// <summary>
    /// Deletes a cash flow account with its company mappings, used by the Delete page and by
    /// Delete Selected on IndexSf.
    /// <list type="bullet">
    /// <item>The mappings go first: their foreign key is Restrict.</item>
    /// <item>Its own transactions block the delete in the database (Restrict, SQL error 547).</item>
    /// <item>Payment methods and transactor transactions keep the account in a plain CfAccountId
    /// column with no foreign key: the database would let the delete through and leave them
    /// pointing at a missing account, so they are checked here first.</item>
    /// </list>
    /// </summary>
    public static class CashFlowAccountDeletion
    {
        /// <summary>
        /// Deletes in one SaveChanges (atomic). Returns null on success, otherwise the error to show.
        /// </summary>
        public static async Task<string> DeleteAsync(ApiDbContext context, CashFlowAccount account)
        {
            var usedBy = await GetUsageAsync(context, account.Id);
            if (usedBy.Count > 0)
            {
                return $"{account.Code}: used by {string.Join(", ", usedBy)}, cannot be deleted";
            }

            context.CashFlowAccountCompanyMappings.RemoveRange(
                context.CashFlowAccountCompanyMappings.Where(m => m.CashFlowAccountId == account.Id));
            context.CashFlowAccounts.Remove(account);
            try
            {
                await context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException ex)
            {
                return ex.GetBaseException() is SqlException { Number: 547 }
                    ? $"{account.Code}: the account has transactions, cannot be deleted"
                    : $"{account.Code}: delete failed ({ex.GetBaseException().Message})";
            }
        }

        /// <summary>What uses the account through a CfAccountId column without a foreign key.</summary>
        public static async Task<List<string>> GetUsageAsync(ApiDbContext context, int accountId)
        {
            var usedBy = new List<string>();

            var methods = await context.PaymentMethods
                .Where(p => p.CfAccountId == accountId)
                .OrderBy(p => p.Code)
                .Select(p => p.Code)
                .ToListAsync();
            if (methods.Count > 0)
            {
                usedBy.Add($"payment methods {string.Join(", ", methods)}");
            }

            if (await context.TransactorTransactions.AnyAsync(t => t.CfAccountId == accountId))
            {
                usedBy.Add("transactor transactions");
            }

            return usedBy;
        }
    }
}
