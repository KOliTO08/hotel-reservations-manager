using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Employees list - visible ONLY for the administrator (full CRUD).</summary>
    public class UsersView : PagedGrid
    {
        private readonly ComboBox cmbField;
        private readonly TextBox txtSearch;

        public UsersView()
        {
            cmbField = AddComboFilter("Filter by", new object[] { "Username", "First name", "Middle name", "Last name", "Email" }, 130);
            txtSearch = AddTextFilter("contains", 180);

            AddAction("New", Theme.Primary, (s, e) => Create());
            AddAction("Edit", Theme.Info, (s, e) => Edit());
            AddAction("Delete", Theme.Danger, (s, e) => Delete());
            RowDoubleClicked += id => Edit();

            DataProvider = LoadTable;
        }

        private DataTable LoadTable()
        {
            string q = txtSearch.Text.Trim();
            Func<User, string> field = (string)cmbField.SelectedItem! switch
            {
                "First name" => u => u.FirstName,
                "Middle name" => u => u.MiddleName,
                "Last name" => u => u.LastName,
                "Email" => u => u.Email,
                _ => u => u.Username
            };

            var t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            t.Columns.Add("USERNAME");
            t.Columns.Add("NAME");
            t.Columns.Add("EGN");
            t.Columns.Add("PHONE");
            t.Columns.Add("EMAIL");
            t.Columns.Add("HIRED");
            t.Columns.Add("RELEASED");
            t.Columns.Add("STATUS");

            foreach (var u in Database.Users.Where(u => field(u).Contains(q, StringComparison.OrdinalIgnoreCase)).OrderBy(u => u.Username))
            {
                string status = u.ReleaseDate != null ? "Released" : u.IsActive ? "Active" : "Inactive";
                t.Rows.Add(u.Id, u.Username + (u.IsAdmin ? " (admin)" : ""), u.FullName, u.Egn, u.Phone, u.Email,
                    u.HireDate.ToString("dd MMM yyyy"), u.ReleaseDate?.ToString("dd MMM yyyy") ?? "-", status);
            }
            return t;
        }

        private User? Selected()
        {
            var id = RequireSelection();
            return id == null ? null : Database.GetUser(id.Value);
        }

        private void Create()
        {
            using var f = new UserEditForm();
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Edit()
        {
            var u = Selected();
            if (u == null) return;
            using var f = new UserEditForm(u);
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Delete()
        {
            var u = Selected();
            if (u == null) return;

            if (u.Id == Database.CurrentUser?.Id || u.IsAdmin)
            {
                MessageBox.Show("The administrator account cannot be deleted.", "Cannot delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            // reservations must keep the employee who made them -> deactivate instead
            int count = Database.Reservations.Count(r => r.UserId == u.Id);
            if (count > 0)
            {
                MessageBox.Show($"{u.Username} has made {count} reservation(s) and must stay in the database.\n" +
                                "Edit the employee and mark him/her as released or inactive instead.",
                    "Cannot delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete employee {u.FullName} ({u.Username})?", "Delete employee",
                    MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            Database.Users.Remove(u);
            Database.SaveData();
            RefreshData();
        }
    }
}
