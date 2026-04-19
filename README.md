# Simple Store Simulator

A cross-platform F# store simulator with a modern graphical user interface built using Avalonia FuncUI.

## Features

### Authentication
- User login and registration system
- Role-based access control (Administrator/Customer)
- Default administrator credentials: `admin` / `admin123`

### Administrator Dashboard
- **Analytics Module** - Revenue tracking, order statistics, and user metrics
- **Product Management** - Add, view, and remove products from inventory
- **Coupon System** - Create and manage discount codes
- **User Administration** - Manage user accounts and permissions
- **Order Management** - View and track all customer orders

### Customer Interface
- Browse products with card-based layout
- Advanced search and category filtering
- Shopping cart with quantity adjustment
- Discount coupon application
- Complete order history

## Technology Stack

- **F# .NET 8** - Functional programming language and runtime
- **Avalonia FuncUI** - Cross-platform GUI framework with F# domain-specific language
- **SQLite** - Embedded relational database for local data persistence
- **Fluent Dark Theme** - Modern user interface design system

## F# Programming Concepts

This project demonstrates several key functional programming concepts:

| Concept | Implementation |
|---------|----------------|
| Discriminated Unions | `Role = Admin \| Customer` |
| Records | `type Product = { Id; Name; Price... }` |
| Immutable Data Structures | Cart operations return new instances |
| Pure Functions | `CartModule.addItem cart id qty` |
| Pattern Matching | Type-safe branching throughout codebase |
| Map Data Structure | Product catalog implementation using `Map<int, Product>` |

## Installation and Execution

### Prerequisites
- .NET 8 SDK or later
- Compatible operating system (Windows, macOS, or Linux)

### Running the Application

```bash
cd SimpleStore
dotnet run
```

## Project Architecture

```
SimpleStore/
├── Models.fs          # Core domain types and data structures
├── Database.fs        # SQLite database operations
├── Auth.fs            # Authentication and authorization
├── CartModule.fs      # Immutable shopping cart operations
├── Pricing.fs         # Price calculation and discount logic
├── Theme.fs           # User interface styling and theming
├── Views/
│   ├── Components.fs  # Reusable user interface components
│   ├── LoginView.fs   # Login screen implementation
│   ├── AdminView.fs   # Administrator dashboard
│   └── StoreView.fs   # Customer store interface
├── Shell.fs           # Application navigation and routing
└── Program.fs         # Application entry point

SimpleStore.Tests/
├── CartTests.fs       # Shopping cart module test suite
└── PricingTests.fs    # Pricing calculation test suite
```

## Testing

### Running the Test Suite

```bash
cd SimpleStore.Tests
dotnet test
```

The test suite includes 31 comprehensive unit tests covering:
- Shopping cart operations
- Price calculation algorithms
- Discount application logic
- Data validation

All tests utilize the xUnit testing framework and follow the Arrange-Act-Assert pattern.

## Database

The application uses SQLite for data persistence with the following schema:

- **Users** - User accounts and authentication credentials
- **Products** - Product inventory and details
- **Orders** - Customer order history
- **Coupons** - Discount code management
- **Wishlist** - Customer product favorites

The database is automatically initialized on first run with sample data for demonstration purposes.

## Development

### Building the Project

```bash
dotnet build
```

### Running in Debug Mode

```bash
dotnet run --configuration Debug
```

### Running Tests with Coverage

```bash
dotnet test /p:CollectCoverage=true
```

## License

This project is provided as educational software for learning functional programming concepts in F#.

## Authors

Developed as a demonstration of functional programming principles using F# and Avalonia FuncUI.

## Acknowledgments

- Avalonia UI Team - Cross-platform UI framework
- F# Software Foundation - Language and ecosystem support
- SQLite Development Team - Embedded database engine
