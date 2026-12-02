using System;
using System.Data;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Clients (guests) list. Every user has full CRUD here.</summary>
    public class ClientsView : PagedGrid
    {
        private readonly TextBox txtFirst, txtLast;

        public ClientsView()
        {
            txtFirst = AddTextFilter("First name");
            txtLast = AddTextFilter("Last name");

            AddAction("New", Theme.Primary, (s, e) => Create());
            AddAction("Edit", Theme.Info, (s, e) => Edit());
            AddAction("Reservations", Theme.Neutral, (s, e) => History(), 140);
            AddAction("Delete", Theme.Danger, (s, e) => Delete());
            RowDoubleClicked += id => History();

            DataProvider = LoadTable;
        }

        private DataTable LoadTable()
        {
            string first = txtFirst.Text.Trim(), last = txtLast.Text.Trim();

            var t = new DataTable();
            t.Columns.Add("Id", typeof(int));
            t.Columns.Add("FIRST NAME");
            t.Columns.Add("LAST NAME");
            t.Columns.Add("PHONE");
            t.Columns.Add("EMAIL");
            t.Columns.Add("AGE");
            t.Columns.Add("RESERVATIONS", typeof(int));

            foreach (var c in Database.Clients
                         .Where(c => c.FirstName.Contains(first, StringComparison.OrdinalIgnoreCase) &&
                                     c.LastName.Contains(last, StringComparison.OrdinalIgnoreCase))
                         .OrderBy(c => c.LastName).ThenBy(c => c.FirstName))
            {
                int count = Database.Reservations.Count(r => r.ClientIds.Contains(c.Id));
                t.Rows.Add(c.Id, c.FirstName, c.LastName, c.Phone, c.Email, c.IsAdult ? "Adult" : "Child", count);
            }
            return t;
        }

        private Client? Selected()
        {
            var id = RequireSelection();
            return id == null ? null : Database.GetClient(id.Value);
        }

        private void Create()
        {
            using var f = new ClientEditForm();
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void Edit()
        {
            var c = Selected();
            if (c == null) return;
            using var f = new ClientEditForm(c);
            if (f.ShowDialog(this) == DialogResult.OK) RefreshData();
        }

        private void History()
        {
            var c = Selected();
            if (c == null) return;
            using var f = new ClientHistoryForm(c);
            f.ShowDialog(this);
        }

        private void Delete()
        {
            var c = Selected();
            if (c == null) return;

            // keep the history: a client that appears in a reservation cannot be deleted
            int used = Database.Reservations.Count(r => r.ClientIds.Contains(c.Id));
            if (used > 0)
            {
                MessageBox.Show($"{c.FullName} is part of {used} reservation(s) and cannot be deleted.\nDelete or edit those reservations first.",
                    "Cannot delete", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }

            if (MessageBox.Show($"Delete client {c.FullName}?", "Delete client", MessageBoxButtons.YesNo, MessageBoxIcon.Warning) != DialogResult.Yes)
                return;

            Database.Clients.Remove(c);
            Database.SaveData();
            RefreshData();
        }
    }
}
