using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows.Forms;

namespace HotelReservations
{
    /// <summary>Add / edit an employee account (administrator only).</summary>
    public class UserEditForm : EditDialog
    {
        private readonly User? existing;   // null = new user
        private readonly TextBox txtUsername, txtPassword, txtFirst, txtMiddle, txtLast, txtEgn, txtPhone, txtEmail;
        private readonly DateTimePicker dtpHire, dtpRelease;
        private readonly CheckBox chkActive, chkReleased;

        public UserEditForm(User? user = null) : base(user == null ? "New employee" : "Edit employee")
        {
            existing = user;

            txtUsername = AddField("Username", NewTextBox("e.g. ivan.petrov", maxLength: 20));
            txtPassword = AddField("Password", NewTextBox(user == null ? "min. 6 characters" : "leave empty to keep current", password: true));
            txtFirst    = AddField("First name", NewTextBox(maxLength: 50));
            txtMiddle   = AddField("Middle name", NewTextBox(maxLength: 50));
            txtLast     = AddField("Last name", NewTextBox(maxLength: 50));
            txtEgn      = AddField("EGN", NewTextBox("10 digits", maxLength: 10));
            txtPhone    = AddField("Phone", NewTextBox("e.g. 0888123456", maxLength: 10));
            txtEmail    = AddField("Email", NewTextBox("name@example.com"));
            dtpHire     = AddField("Hire date", NewDatePicker());
            chkActive   = AddField("Account", NewCheckBox("Active"));
            chkReleased = AddField("Released", NewCheckBox("Employee no longer works here"));
            dtpRelease  = AddField("Release date", NewDatePicker());
            AddNote("Released or inactive employees cannot log in. They stay in the database together with their reservations.");

            chkReleased.CheckedChanged += (s, e) =>
            {
                dtpRelease.Enabled = chkReleased.Checked;
                if (chkReleased.Checked) chkActive.Checked = false;   // a released employee is inactive
            };

            // fill the form
            if (user != null)
            {
                txtUsername.Text = user.Username;
                txtFirst.Text = user.FirstName;
                txtMiddle.Text = user.MiddleName;
                txtLast.Text = user.LastName;
                txtEgn.Text = user.Egn;
                txtPhone.Text = user.Phone;
                txtEmail.Text = user.Email;
                dtpHire.Value = user.HireDate;
                chkActive.Checked = user.IsActive;
                chkReleased.Checked = user.ReleaseDate != null;
                dtpRelease.Value = user.ReleaseDate ?? DateTime.Today;

                // the administrator must not lock himself out
                if (user.Id == Database.CurrentUser?.Id)
                {
                    chkActive.Enabled = false;
                    chkReleased.Enabled = false;
                }
            }
            else
            {
                dtpHire.Value = DateTime.Today;
                chkActive.Checked = true;
                dtpRelease.Value = DateTime.Today;
            }
            dtpRelease.Enabled = chkReleased.Checked;
        }

        protected override List<string> Save()
        {
            var errors = new List<string>();
            string username = txtUsername.Text.Trim();

            Check(errors, Validation.Username(username));
            if (Database.Users.Any(u => u.Username.Equals(username, StringComparison.OrdinalIgnoreCase) && u.Id != existing?.Id))
                errors.Add("This username is already taken.");

            // password is required for a new user, optional when editing
            if (existing == null || txtPassword.Text.Length > 0)
                Check(errors, Validation.Password(txtPassword.Text));

            Check(errors, Validation.Name(txtFirst.Text, "First name"));
            Check(errors, Validation.Name(txtMiddle.Text, "Middle name"));
            Check(errors, Validation.Name(txtLast.Text, "Last name"));

            Check(errors, Validation.Egn(txtEgn.Text));
            if (Database.Users.Any(u => u.Egn == txtEgn.Text.Trim() && u.Id != existing?.Id))
                errors.Add("Another employee with this EGN already exists.");

            Check(errors, Validation.Phone(txtPhone.Text));
            Check(errors, Validation.Email(txtEmail.Text));

            if (dtpHire.Value.Date > DateTime.Today)
                errors.Add("Hire date cannot be in the future.");
            if (chkReleased.Checked && dtpRelease.Value.Date < dtpHire.Value.Date)
                errors.Add("Release date cannot be before the hire date.");

            if (errors.Count > 0) return errors;

            // ---------- save ----------
            var u = existing ?? new User { Id = Database.NextId(Database.Users, x => x.Id) };
            u.Username = username;
            if (txtPassword.Text.Length > 0) u.PasswordHash = PasswordHasher.Hash(txtPassword.Text);
            u.FirstName = txtFirst.Text.Trim();
            u.MiddleName = txtMiddle.Text.Trim();
            u.LastName = txtLast.Text.Trim();
            u.Egn = txtEgn.Text.Trim();
            u.Phone = txtPhone.Text.Trim();
            u.Email = txtEmail.Text.Trim();
            u.HireDate = dtpHire.Value.Date;
            u.IsActive = chkActive.Checked;
            u.ReleaseDate = chkReleased.Checked ? dtpRelease.Value.Date : null;

            if (existing == null) Database.Users.Add(u);
            Database.SaveData();
            return errors;
        }
    }
}
