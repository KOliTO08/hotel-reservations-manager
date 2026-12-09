using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>
    /// Create / edit a reservation.
    /// Room and guests are chosen from records that already exist in the database.
    /// Only rooms that are free for the chosen dates are offered.
    /// The total price is recalculated live.
    /// </summary>
    public class ReservationEditForm : EditDialog
    {
        private readonly Reservation? existing;
        private readonly DateTimePicker dtpIn, dtpOut;
        private readonly ComboBox cmbRoom;
        private readonly CheckBox chkBreakfast, chkAllInclusive;
        private readonly TextBox txtSearch;
        private readonly CheckedListBox lstClients;
        private readonly Label lblSummary, lblTotal;

        // selected guests are kept here, so a search does not lose the ticks
        private readonly HashSet<int> selectedClientIds = new HashSet<int>();
        private bool fillingList;

        public ReservationEditForm(Reservation? reservation = null) : base(reservation == null ? "New reservation" : $"Edit reservation #{reservation.Id}", 600)
        {
            existing = reservation;

            dtpIn  = AddField("Check-in", NewDatePicker());
            dtpOut = AddField("Check-out", NewDatePicker());
            cmbRoom = AddField("Room", new ComboBox { DropDownStyle = ComboBoxStyle.DropDownList, Font = Theme.Body });
            AddNote("Only rooms that are free for the selected dates are listed.");

            var extras = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            chkBreakfast = NewCheckBox($"Breakfast (+{Pricing.BreakfastPerPerson:0} €/person/night)");
            chkAllInclusive = NewCheckBox($"All inclusive (+{Pricing.AllInclusivePerPerson:0} €/person/night)");
            chkBreakfast.Margin = new Padding(0, 0, 0, 4);
            var extrasCol = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
            extrasCol.Controls.Add(chkBreakfast);
            extrasCol.Controls.Add(chkAllInclusive);
            extras.Controls.Add(extrasCol);
            AddField("Extras", extras);

            // ---- guests: search + "new client" + checklist ----
            var searchRow = new FlowLayoutPanel { AutoSize = true, WrapContents = false };
            txtSearch = new TextBox { Width = 270, Font = Theme.Body, BorderStyle = BorderStyle.FixedSingle, PlaceholderText = "Search guest by name, phone or email", Margin = new Padding(0, 4, 8, 0) };
            var btnNewClient = Theme.CreateButton("+ New client", Theme.Info, 130, 32);
            btnNewClient.Margin = Padding.Empty;
            searchRow.Controls.Add(txtSearch);
            searchRow.Controls.Add(btnNewClient);
            AddField("Guests", searchRow);

            lstClients = AddField("", new CheckedListBox { Width = 410, Height = 170, Font = Theme.Body, CheckOnClick = true, BorderStyle = BorderStyle.FixedSingle });

            lblSummary = AddField("Summary", new Label { AutoSize = true, Font = Theme.Small, ForeColor = Theme.TextMuted, MaximumSize = new Size(410, 0) });
            lblTotal   = AddField("Amount due", new Label { AutoSize = true, Font = Theme.Stat, ForeColor = Theme.Primary });

            // ---------- initial values ----------
            if (reservation != null)
            {
                // allow an already started reservation to keep its past check-in date
                dtpIn.MinDate = reservation.CheckIn.Date < DateTime.Today ? reservation.CheckIn.Date : DateTime.Today;
                dtpIn.Value = reservation.CheckIn.Date;
                dtpOut.Value = reservation.CheckOut.Date;
                chkBreakfast.Checked = reservation.Breakfast;
                chkAllInclusive.Checked = reservation.AllInclusive;
                foreach (var id in reservation.ClientIds) selectedClientIds.Add(id);
            }
            else
            {
                dtpIn.MinDate = DateTime.Today;
                dtpIn.Value = DateTime.Today;
                dtpOut.Value = DateTime.Today.AddDays(1);
            }

            FillRooms();
            FillClients();
            UpdateSummary();

            // ---------- events ----------
            dtpIn.ValueChanged += (s, e) =>
            {
                if (dtpOut.Value.Date <= dtpIn.Value.Date) dtpOut.Value = dtpIn.Value.Date.AddDays(1);
                FillRooms();
                UpdateSummary();
            };
            dtpOut.ValueChanged += (s, e) => { FillRooms(); UpdateSummary(); };
            cmbRoom.SelectedIndexChanged += (s, e) => UpdateSummary();
            chkBreakfast.CheckedChanged += (s, e) => { if (chkBreakfast.Checked) chkAllInclusive.Checked = false; UpdateSummary(); };
            chkAllInclusive.CheckedChanged += (s, e) => { if (chkAllInclusive.Checked) chkBreakfast.Checked = false; UpdateSummary(); };
            txtSearch.TextChanged += (s, e) => FillClients();
            lstClients.ItemCheck += LstClients_ItemCheck;
            btnNewClient.Click += BtnNewClient_Click;
        }

        private Room? SelectedRoom => (cmbRoom.SelectedItem as ComboItem<Room>)?.Value;
        private List<Client> SelectedClients => selectedClientIds.Select(Database.GetClient).Where(c => c != null).Select(c => c!).ToList();

        /// <summary>Shows only the rooms that have no other reservation in the chosen period.</summary>
        private void FillRooms()
        {
            int? keepId = SelectedRoom?.Id ?? existing?.RoomId;
            cmbRoom.Items.Clear();

            foreach (var r in Database.Rooms.OrderBy(r => r.Number))
            {
                if (!Database.IsRoomAvailable(r.Id, dtpIn.Value, dtpOut.Value, existing?.Id ?? 0)) continue;
                string text = $"{r.Number}  ·  {Theme.RoomTypeName(r.Type)}  ·  up to {r.Capacity}  ·  {r.PriceAdult:0.##} / {r.PriceChild:0.##} €";
                cmbRoom.Items.Add(new ComboItem<Room>(text, r));
                if (r.Id == keepId) cmbRoom.SelectedIndex = cmbRoom.Items.Count - 1;
            }

            if (cmbRoom.Items.Count > 0 && cmbRoom.SelectedIndex < 0) cmbRoom.SelectedIndex = 0;
        }

        private void FillClients()
        {
            fillingList = true;
            string q = txtSearch.Text.Trim();
            lstClients.Items.Clear();

            var clients = Database.Clients
                .Where(c => q.Length == 0 ||
                            c.FullName.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            c.Phone.Contains(q) ||
                            c.Email.Contains(q, StringComparison.OrdinalIgnoreCase) ||
                            selectedClientIds.Contains(c.Id))            // always keep selected guests visible
                .OrderBy(c => c.LastName).ThenBy(c => c.FirstName);

            foreach (var c in clients)
            {
                string text = $"{c.FullName}  ·  {(c.IsAdult ? "adult" : "child")}  ·  {c.Phone}";
                int index = lstClients.Items.Add(new ComboItem<Client>(text, c));
                lstClients.SetItemChecked(index, selectedClientIds.Contains(c.Id));
            }
            fillingList = false;
        }

        private void LstClients_ItemCheck(object? sender, ItemCheckEventArgs e)
        {
            if (fillingList) return;
            var c = ((ComboItem<Client>)lstClients.Items[e.Index]).Value;
            if (e.NewValue == CheckState.Checked) selectedClientIds.Add(c.Id);
            else selectedClientIds.Remove(c.Id);
            // ItemCheck fires BEFORE the change is applied -> update the summary afterwards
            BeginInvoke(new Action(UpdateSummary));
        }

        private void BtnNewClient_Click(object? sender, EventArgs e)
        {
            using var f = new ClientEditForm();
            if (f.ShowDialog(this) == DialogResult.OK && f.Result != null)
            {
                selectedClientIds.Add(f.Result.Id);   // tick the new guest right away
                txtSearch.Clear();
                FillClients();
                UpdateSummary();
            }
        }

        private void UpdateSummary()
        {
            int nights = Math.Max(0, (dtpOut.Value.Date - dtpIn.Value.Date).Days);
            var guests = SelectedClients;
            int adults = guests.Count(g => g.IsAdult);
            var room = SelectedRoom;

            if (room == null)
            {
                lblSummary.Text = cmbRoom.Items.Count == 0
                    ? "No free rooms for these dates. Choose other dates."
                    : "Select a room.";
                lblSummary.ForeColor = Theme.Danger;
                lblTotal.Text = Theme.Money(0);
                return;
            }

            bool overCapacity = guests.Count > room.Capacity;
            lblSummary.ForeColor = overCapacity ? Theme.Danger : Theme.TextMuted;
            lblSummary.Text =
                $"{nights} night{(nights == 1 ? "" : "s")}  ·  {guests.Count}/{room.Capacity} guests " +
                $"({adults} adult{(adults == 1 ? "" : "s")}, {guests.Count - adults} child{(guests.Count - adults == 1 ? "" : "ren")})" +
                (overCapacity ? "\nToo many guests for this room!" : "") +
                (Pricing.HasLoyaltyDiscount(guests, existing?.Id ?? 0) ? "\nLoyalty discount -5% applied (a guest has 3+ previous visits)" : "");

            lblTotal.Text = Theme.Money(Pricing.Calculate(room, guests, nights, chkBreakfast.Checked, chkAllInclusive.Checked, existing?.Id ?? 0));
        }

        protected override List<string> Save()
        {
            var errors = new List<string>();
            DateTime checkIn = dtpIn.Value.Date, checkOut = dtpOut.Value.Date;
            var room = SelectedRoom;
            var guests = SelectedClients;

            // ----- dates -----
            bool checkInChanged = existing == null || existing.CheckIn.Date != checkIn;
            if (checkInChanged && checkIn < DateTime.Today)
                errors.Add("Check-in date cannot be in the past.");
            if (checkOut <= checkIn)
                errors.Add("Check-out date must be after the check-in date (at least 1 night).");
            if ((checkOut - checkIn).Days > 90)
                errors.Add("A reservation cannot be longer than 90 nights.");

            // ----- room -----
            if (room == null)
                errors.Add("Please select a free room. If the list is empty, there is no free room for these dates.");
            else if (!Database.IsRoomAvailable(room.Id, checkIn, checkOut, existing?.Id ?? 0))
                errors.Add($"Room {room.Number} is already reserved for (part of) this period.");

            // ----- guests -----
            if (guests.Count == 0)
                errors.Add("Select at least one guest. Add the client first if he/she is new.");
            else
            {
                if (!guests.Any(g => g.IsAdult))
                    errors.Add("At least one guest must be an adult.");
                if (room != null && guests.Count > room.Capacity)
                    errors.Add($"Room {room.Number} has capacity for {room.Capacity} people, but {guests.Count} guests are selected.");

                // the same person cannot sleep in two rooms at the same time
                foreach (var g in guests)
                {
                    var clash = Database.Reservations.FirstOrDefault(r => r.Id != (existing?.Id ?? 0) &&
                        r.ClientIds.Contains(g.Id) && r.CheckIn.Date < checkOut && checkIn < r.CheckOut.Date);
                    if (clash != null)
                        errors.Add($"{g.FullName} already has reservation #{clash.Id} in this period.");
                }
            }

            if (errors.Count > 0) return errors;

            // ---------- save ----------
            var res = existing ?? new Reservation
            {
                Id = Database.NextId(Database.Reservations, x => x.Id),
                UserId = Database.CurrentUser!.Id          // employee who made the reservation
            };
            res.RoomId = room!.Id;
            res.ClientIds = guests.Select(g => g.Id).ToList();
            res.CheckIn = checkIn;
            res.CheckOut = checkOut;
            res.Breakfast = chkBreakfast.Checked;
            res.AllInclusive = chkAllInclusive.Checked;
            res.TotalPrice = Pricing.Calculate(room, guests, res.Nights, res.Breakfast, res.AllInclusive, res.Id);

            if (existing == null) Database.Reservations.Add(res);
            Database.UpdateRoomAvailability();
            Database.SaveData();
            return errors;
        }
    }
}
