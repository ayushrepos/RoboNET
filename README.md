# RoboNET

A robotics and electronics parts store built with ASP.NET Core MVC and MySQL. It has a McMaster-style storefront, an admin panel for managing the catalog, and a checkout that verifies the customer's phone number with an OTP before saving the order as Cash on Delivery.

![RoboNET home page](docs/screenshots/home.png)

## What's included

- Storefront with categories, search, product pages, featured products, and a session cart
- Admin panel for products and categories, including stock, featured flags, and search/filter
- ASP.NET Core Identity accounts: customer sign in and sign up pages (`/Account/Login`, `/Account/Signup`), plus admin login with an `Admin` role policy
- Sign-in is required before a customer can place an order through checkout
- Checkout with customer name, email, delivery address, and phone verification
- Cash on Delivery only, shown on the order page, verification page, and confirmation
- Orders and order items saved in MySQL, with product stock reduced in the same transaction
- Admin Orders page for viewing customer details, items, totals, and payment method

## Screenshots

| Product page | Order page |
| --- | --- |
| ![Product page](docs/screenshots/product.png) | ![Order page](docs/screenshots/cart.png) |

| Checkout | Phone verification |
| --- | --- |
| ![Checkout page](docs/screenshots/checkout.png) | ![Phone verification](docs/screenshots/phone-verification.png) |

| Order confirmation | Admin orders |
| --- | --- |
| ![Order confirmation](docs/screenshots/order-confirmation.png) | ![Admin orders](docs/screenshots/admin-orders.png) |

![Admin products](docs/screenshots/admin-products.png)

## Checkout flow

1. On the order page, guests see **Sign In to Order** and go to `/Account/Login`, where they can also create an account. Signed-in customers use **Place Order**, which opens `/Checkout`.
2. The customer enters their name, email, and delivery address.
3. The next page asks for a mobile number. **Send OTP** generates a 6-digit code and sends it through the configured SMS sender.
4. The customer enters the code. It expires after 5 minutes, resend has a 30-second cooldown, and 5 wrong attempts lock the code until a new one is requested.
5. After the code matches, the order is written to MySQL and stock is reduced. The cart is cleared and the confirmation page shows the order number.

Orders are not stored before the phone number is verified. If stock changes before confirmation, the order fails with a stock message and nothing is written to the database.

## Admin

Default login from `RoboNET/appsettings.json`:

- Username: `admin` (or `admin@robonet.local`)
- Password: `Admin123`

Admin pages live under `/Admin`:

- `/Admin` - dashboard
- `/Admin/Products` - product list and editing
- `/Admin/Categories` - category list and editing
- `/Admin/Orders` - orders placed through checkout

Identity users, roles, and login cookies use a local SQLite database (`robonet-identity.db`) that is created and seeded on first run. The admin account and password come from the `Admin` section in `appsettings.json`, so change those values before putting this anywhere public.

## Running locally

You need the .NET 11 SDK and MySQL 8.

1. Create the `robo_net` database (utf8mb4) and run the SQL files in order:
   - `database/store.sql`
   - `database/orders.sql`

   You can run them with the MySQL client or Workbench. `store.sql` creates the `category` and `product` tables with sample data; `orders.sql` adds `orders` and `order_item`.

2. Check the connection string in `RoboNET/appsettings.json`. The local default is:

   ```
   Server=localhost;Database=robo_net;User=root;Password=;
   ```

3. Restore and run the app:

   ```
   cd RoboNET
   dotnet restore
   dotnet run
   ```

   The launch profiles use `http://localhost:5053` and `https://localhost:7029` (the HTTPS profile also exposes HTTP on 5053).

## OTP and SMS setup

The SMS settings are under `Sms` in `RoboNET/appsettings.json`.

The default provider is `Log`:

```json
"Sms": {
  "Provider": "Log",
  "DefaultCountryCode": "+91"
}
```

This only works in the Development environment. The code is written to the app log, and the verification page shows it in a small local-testing note so checkout can be tested without an SMS account. In Production, `Log` is refused and the page shows a send failure instead of pretending a message went out.

For real messages, switch to Twilio and fill in the credentials:

```json
"Sms": {
  "Provider": "Twilio",
  "DefaultCountryCode": "+91",
  "Twilio": {
    "AccountSid": "AC...",
    "AuthToken": "...",
    "FromNumber": "+1..."
  }
}
```

Keep real credentials out of git. Use user secrets or environment variables for those values. Numbers without a country code are prefixed with `DefaultCountryCode`; international numbers should start with `+`.

## Project layout

```
database/                 SQL scripts for the catalog and orders
docs/screenshots/         README screenshots
RoboNET/
  Controllers/            Storefront, cart, checkout, admin, and account controllers
  Data/                   MySQL repository and Identity DbContext/seeder
  Models/                 Storefront, admin, and order view models
  Services/               Session cart, checkout session helpers, SMS sender
  Views/                  Razor views, shared store/admin/checkout styles
  appsettings.json        Connection strings, admin seed login, SMS settings
```

## Known limits

- Cash on Delivery is the only payment method.
- New orders start as `Pending`; there is no status workflow or cancellation flow yet.
- Catalog images are the placeholder cube artwork from the storefront.
- Real SMS delivery needs a Twilio account and sender number.
