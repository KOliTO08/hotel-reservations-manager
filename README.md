# Hotel Reservations Manager

A desktop system for managing hotel reservations: employees, guests, rooms and bookings,
with price calculation, filtering, paging and validation on every form.

Built with C# Windows Forms (.NET 10) on the same foundation as the Paid Leave project
(shared `Theme.cs`, login window, JSON "database", screens built in code).
Assignment: "Hotel Reservations Manager" (it-kariera.mon.bg).

## Requirements
- Windows 10/11
- Visual Studio 2022 or newer with the ".NET desktop development" workload
- .NET 10 SDK

## How to run
1. Clone the repository and open `HotelReservations.csproj` in Visual Studio.
2. Press F5 (or run `dotnet run` in the project folder).
3. Sign in with one of the demo accounts below. 
On first start `hotel_data.json` is created next to the .exe with demo data.
   Delete that file to reset everything.

## Demo accounts
| Username | Password    | Role                                   |
|----------|-------------|----------------------------------------|
| admin    | admin123    | Administrator (everything + Employees) |
| employee | employee123 | Ordinary employee                      |
| former   | former123   | Released employee – login is denied    |

## Files
| File | What it does |
|------|--------------|
| Models.cs | User, Client, Room, RoomType, Reservation, AppData |
| Database.cs | JSON save/load, demo data, room availability, `Pricing`, `PasswordHasher` (PBKDF2) |
| Validation.cs | Phone (max 10), email, EGN (with checksum), names, username, password |
| Theme.cs | Colors, fonts, buttons, cards, header, grid styling |
| PagedGrid.cs | Reusable table with filters, paging (10 / 25 / 50) and action buttons |
| LoginForm.cs | Login; blocks inactive / released employees |
| MainDashboard.cs | Header, sidebar menu, stat cards, switches sections |
| ReservationsView.cs / ReservationEditForm.cs / ReservationDetailsForm.cs | Reservations CRUD + details with guest list |
| ClientsView.cs / ClientEditForm.cs / ClientHistoryForm.cs | Clients CRUD + paged reservation history |
| RoomsView.cs / RoomEditForm.cs | Rooms (view for all, CRUD for admin) |
| UsersView.cs / UserEditForm.cs | Employees CRUD (admin only) |
| EditDialog.cs | Base class for all Add/Edit dialogs (label + input rows, Save/Cancel, validation box) |

## Requirements → implementation
- **Users**: only `admin` sees the *Employees* section. All required fields, filter by username /
  first / middle / last name / email, paging 10/25/50. Released or inactive employees cannot log in
  but stay in the database with their reservations (a user with reservations cannot be deleted).
- **Clients**: CRUD, filter by first and last name, paging, "Reservations" button shows the client's
  history (paged, filter by status). Clients used in reservations cannot be deleted.
- **Rooms**: capacity, type (two single beds, apartment, double bed, penthouse, maisonette), free,
  adult price, child price, number. Filter by capacity, type and free/occupied. Only admin can edit.
- **Reservations**: any user, full CRUD. Room and guests are picked from existing records; only rooms
  free for the chosen dates are offered; "+ New client" adds a guest without leaving the form.
  The amount due is calculated live:
  `nights × (Σ adult/child bed price + extra per person)` where breakfast = 15 €/person/night,
  all inclusive = 40 €/person/night (includes breakfast, so it is never charged twice).
- **Free after check-out**: `Database.UpdateRoomAvailability()` runs on start-up and on every refresh,
  so a room becomes *Free* automatically once the check-out date has passed.
- **Validation** (examples): phone ≤ 10 digits, valid email, valid EGN, unique username/EGN/room number,
  check-out after check-in, check-in not in the past, guests ≤ room capacity, at least one adult,
  the same guest cannot be in two overlapping reservations, release date not before hire date.

## Notes
- Data is stored in `hotel_data.json` next to the .exe (not committed to Git). Passwords are stored as PBKDF2 hashes.
- The assignment describes a web app with a database; this version is a desktop app with JSON storage.
