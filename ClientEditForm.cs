using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Add / edit a hotel guest.</summary>
    public class ClientEditForm : EditDialog
    {
        private readonly Client? existing;
        private readonly TextBox txtFirst, txtLast, txtPhone, txtEmail;
        private readonly CheckBox chkAdult;

        /// <summary>The saved client (useful when the form is opened from a reservation).</summary>
        public Client? Result { get; private set; }

        public ClientEditForm(Client? client = null) : base(client == null ? "New client" : "Edit client", 480)
        {
            existing = client;

            txtFirst = AddField("First name", NewTextBox(maxLength: 50));
            txtLast  = AddField("Last name", NewTextBox(maxLength: 50));
            txtPhone = AddField("Phone", NewTextBox("e.g. 0888123456", maxLength: 10));
            txtEmail = AddField("Email", NewTextBox("name@example.com"));
            chkAdult = AddField("Age", NewCheckBox("Adult (18+ years)"));
            AddNote("Adults pay the adult bed price, children pay the child bed price.");

            if (client != null)
            {
                txtFirst.Text = client.FirstName;
                txtLast.Text = client.LastName;
                txtPhone.Text = client.Phone;
                txtEmail.Text = client.Email;
                chkAdult.Checked = client.IsAdult;
            }
            else chkAdult.Checked = true;
        }

        protected override List<string> Save()
        {
            var errors = new List<string>();
            Check(errors, Validation.Name(txtFirst.Text, "First name"));
            Check(errors, Validation.Name(txtLast.Text, "Last name"));
            Check(errors, Validation.Phone(txtPhone.Text));
            Check(errors, Validation.Email(txtEmail.Text));

            if (Database.Clients.Any(c => c.Email.Equals(txtEmail.Text.Trim(), StringComparison.OrdinalIgnoreCase) && c.Id != existing?.Id))
                errors.Add("A client with this email already exists - reuse the existing record.");

            // an adult who is the ONLY adult in a reservation must not become a child
            // (every reservation needs at least one adult)
            if (existing != null && existing.IsAdult && !chkAdult.Checked &&
                Database.Reservations.Any(r => r.ClientIds.Contains(existing.Id) &&
                    r.ClientIds.Count(id => Database.GetClient(id)?.IsAdult == true) == 1))
                errors.Add("This client is the only adult in a reservation and cannot be marked as a child.");

            if (errors.Count > 0) return errors;

            var c = existing ?? new Client { Id = Database.NextId(Database.Clients, x => x.Id) };
            c.FirstName = txtFirst.Text.Trim();
            c.LastName = txtLast.Text.Trim();
            c.Phone = txtPhone.Text.Trim();
            c.Email = txtEmail.Text.Trim();
            c.IsAdult = chkAdult.Checked;

            if (existing == null) Database.Clients.Add(c);
            else RecalculateReservationsFor(c);   // adult/child change affects the price

            Database.SaveData();
            Result = c;
            return errors;
        }

        /// <summary>If a guest changes adult/child, the prices of his future reservations change too.</summary>
        private static void RecalculateReservationsFor(Client c)
        {
            foreach (var r in Database.Reservations.Where(r => r.ClientIds.Contains(c.Id) && r.CheckOut.Date > DateTime.Today))
            {
                var room = Database.GetRoom(r.RoomId);
                if (room == null) continue;
                var guests = r.ClientIds.Select(Database.GetClient).Where(g => g != null).Select(g => g!);
                r.TotalPrice = Pricing.Calculate(room, guests, r.Nights, r.Breakfast, r.AllInclusive, r.Id);
            }
        }
    }
}
