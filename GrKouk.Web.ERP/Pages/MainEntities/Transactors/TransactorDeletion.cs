using System.Linq;
using System.Threading.Tasks;
using GrKouk.Erp.Domain.Shared;
using GrKouk.Web.ERP.Data;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace GrKouk.Web.Erp.Pages.MainEntities.Transactors
{
    /// <summary>
    /// Deletes a transactor with its company mappings, used by the Delete page and by Delete
    /// Selected on IndexSf. The mappings must go first: their foreign key is Restrict, so deleting
    /// the transactor alone fails for every transactor that belongs to a company.
    /// </summary>
    public static class TransactorDeletion
    {
        /// <summary>
        /// Deletes in one SaveChanges (atomic). Returns null on success, otherwise the error to show.
        /// </summary>
        public static async Task<string> DeleteAsync(ApiDbContext context, Transactor transactor)
        {
            context.TransactorCompanyMappings.RemoveRange(
                context.TransactorCompanyMappings.Where(m => m.TransactorId == transactor.Id));
            context.Transactors.Remove(transactor);
            try
            {
                await context.SaveChangesAsync();
                return null;
            }
            catch (DbUpdateException ex)
            {
                return ex.GetBaseException() is SqlException { Number: 547 }
                    ? $"{transactor.Name}: ο συν/νος έχει κινήσεις και δεν μπορεί να διαγραφεί"
                    : $"{transactor.Name}: η διαγραφή απέτυχε ({ex.GetBaseException().Message})";
            }
        }
    }
}
