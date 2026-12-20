# Staybnb - Airbnb Clone

Staybnb is an Airbnb-inspired accommodation booking web application developed to showcase my C# skills. The system allows guests to browse properties, request bookings, and complete check-in steps. Hosts can manage their properties and booking requests, while administrators can manage host applications and user roles.

## Technologies Used

- ASP.NET Core MVC (.NET 8)
- C#
- Entity Framework Core (Code First)
- SQL Server
- ASP.NET Core Identity
- HTML, CSS, JavaScript and Bootstrap
- xUnit for testing

## Project Setup

### 1. Requirements

Before running the project, make sure you have the following installed:

- Visual Studio 2022 (17.8 or later)
- .NET 8 SDK
- ASP.NET and web development workload in Visual Studio
- SQL Server LocalDB or another SQL Server instance
- SQL Server Management Studio (SSMS), if you want to manage the database manually

If you are using LocalDB, make sure the required database components are installed.

### 2. Open the Project

1. Open `Staybnb.sln` in Visual Studio.
2. Restore the NuGet packages if they are not restored automatically.
3. Right-click `Staybnb.Web` in Solution Explorer.
4. Select **Set as Startup Project**.

### 3. Configure the Database

Open `Staybnb.Web/appsettings.json` and check the `DefaultConnection` connection string.

The default configuration uses SQL Server LocalDB:

`Server=(localdb)\MSSQLLocalDB;Database=StaybnbDb;Trusted_Connection=True;MultipleActiveResultSets=true;TrustServerCertificate=True`

If you are using a different SQL Server instance, update the server name in the connection string to match your setup.

For example, you might use `localhost\SQLEXPRESS` if that is the instance installed on your computer. In JSON, escape the backslash as `\\`.

### 4. Create the Database

The project uses Entity Framework Core migrations to create and update the database.

In Visual Studio, open **Tools > NuGet Package Manager > Package Manager Console** and set the Default project to `Staybnb.Web`.

Run the following commands:

`Add-Migration InitialCreate`

`Update-Database`

If you prefer creating the database through SSMS, check the scripts in the `Database` folder and follow the instructions in `Database/README.md`.

Use either the migrations approach or the SQL scripts, rather than both against the same database.

### 5. Run the Application

Once the database is configured, select the HTTPS launch profile and press **F5** in Visual Studio.

The application seeds the required roles and amenities during startup.

## Features

### Guest Features

- Register and log in using ASP.NET Core Identity.
- Browse available accommodation listings.
- Filter properties by city and property type.
- View property details and pricing.
- Select check-in and check-out dates.
- Preview the booking price before submitting a request.
- Request bookings and view booking information.
- Complete the guest check-in process and upload the required document.
- Contact hosts and receive messages and notifications.

### Host Features

- Apply to become a host.
- Submit the required information and property-related image.
- Manage property listings through the host dashboard.
- Activate or deactivate listings.
- Configure check-in requirements and documents.
- Approve or reject booking requests.

### Admin Features

- Review and approve or reject host applications.
- Manage application activity through the admin dashboard.
- View activity logs.
- Manage messages and notifications.

### SuperAdmin Features

- Search for users.
- Promote eligible users to the Admin role.
- Access user management features that are not available to ordinary administrators.

The application uses role-based access control to restrict features according to each user's permissions.

## Booking Price Calculation

The total booking price is calculated using the nightly rate, the number of nights, the cleaning fee, and the service fee.

The calculation is:

- Nightly subtotal = Price per night × Number of nights
- Service fee = 12% of the nightly subtotal
- Total price = Nightly subtotal + Cleaning fee + Service fee

The server recalculates the booking price when processing the request rather than relying only on the price displayed in the browser.

## Testing the Main Workflows

The following workflows can be used to explore the application's functionality once the project has been configured and is running.

1. **Guest registration:** Create an account and browse the available properties.
2. **Booking request:** Open a property, select dates, review the price and submit a booking request.
3. **Host application:** Use the Become a Host option and complete the application.
4. **Host approval:** Sign in with an administrator account and review the host application.
5. **Property management:** Sign in as an approved host and manage listings and booking requests.
6. **Guest check-in:** Complete the check-in steps for an approved booking.
7. **User management:** Sign in with a SuperAdmin account to access user management.
8. **Messaging and notifications:** Explore the messaging, notification and activity log features.

## Development Accounts

The project includes development configuration for testing different user roles.

The development SuperAdmin account is configured in `appsettings.Development.json`. Demo users and sample listings can also be created through the development data seeding configuration.

Check the development configuration for the available account details and settings before testing the workflows.

**Important:** These accounts are for local development only. Change the default passwords before using the application in any shared or production environment. Do not commit real credentials or production secrets to GitHub.

## Project Structure

The solution is organised into the following main projects and folders:

- `Staybnb.Web` - Main web application, including controllers, models, views, view models, data access, services, seeders and static files.
- `Staybnb.Tests` - Unit test project using xUnit.
- `Database` - SQL scripts and database setup instructions.
- `Documentation` - Additional project documentation.

## Adding New Models

When adding a new model to the application:

1. Create the model class in the `Models` folder.
2. Add a corresponding `DbSet` to `Data/ApplicationDbContext.cs` if required.
3. Create a migration using the Package Manager Console.
4. Apply the migration to the database.
5. Update the relevant controllers, view models and views.

For example:

`Add-Migration AddNewModel`

`Update-Database`

Visual Studio scaffolding can also be used to generate MVC controllers and views, depending on the requirements of the feature.

## Troubleshooting

| Problem | Possible solution |
|---|---|
| Cannot connect to `StaybnbDb` | Check the SQL Server instance and connection string. |
| `Invalid object name 'AspNetUsers'` | Make sure the database schema has been created. |
| An object already exists in the database | Check whether SQL scripts and migrations have both been applied. |
| No migrations found | Check the selected project and confirm that the migrations have been created. |
| Build errors | Review the Error List in Visual Studio and resolve the reported errors. |
| HTTPS certificate warning | Trust or accept the development certificate when prompted. |
| NuGet restore errors | Check your internet connection and package restore configuration. |

## Current Project Status

The project structure and implementation have been prepared, but the application has not yet been compiled, run or tested in the development environment used to prepare this repository.

The first build may reveal errors that need to be corrected. The database migration and the main application workflows also need to be verified in a suitable .NET 8 and SQL Server environment.

Other current limitations include:

- Payment processing is simulated rather than connected to a real payment provider.
- Bootstrap and jQuery are loaded from a CDN, so an internet connection is required for those resources.
- Property images are stored in `wwwroot/uploads/properties`.
- Guest documents are stored in `App_Data/GuestDocuments` and are intended to be accessed through the application's authorised document-handling functionality.

## Future Improvements

Possible improvements include integrating a real payment provider, expanding automated test coverage, improving deployment configuration and testing the main booking and check-in workflows in a production-like environment.
