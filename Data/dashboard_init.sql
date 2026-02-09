-- Create table for chart data
CREATE TABLE IF NOT EXISTS ChartData (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    Category TEXT NOT NULL,
    Label TEXT NOT NULL,
    Value REAL NOT NULL
);

-- Create table for tickets
CREATE TABLE IF NOT EXISTS Tickets (
    Id INTEGER PRIMARY KEY,
    Title TEXT NOT NULL,
    Status TEXT NOT NULL,
    StatusClass TEXT NOT NULL,
    AssignedTo TEXT NOT NULL
);

-- Create Warranty table
CREATE TABLE IF NOT EXISTS Warranty (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    ProductName TEXT NOT NULL,
    CustomerName TEXT NOT NULL,
    WarrantyStatus TEXT NOT NULL, -- Active, Expired, Pending
    StartDate TEXT NOT NULL,
    EndDate TEXT NOT NULL,
    ClaimCount INTEGER DEFAULT 0,
    CreatedBy TEXT DEFAULT 'System'
);

-- Create Estate table
CREATE TABLE IF NOT EXISTS Estate (
    Id INTEGER PRIMARY KEY AUTOINCREMENT,
    PropertyAddress TEXT NOT NULL,
    PropertyType TEXT NOT NULL, -- Residential, Commercial, Industrial
    EstateStatus TEXT NOT NULL, -- Available, Sold, Pending, Lease
    Price REAL NOT NULL,
    AreaSqFt INTEGER NOT NULL,
    ListingDate TEXT NOT NULL,
    AgentName TEXT NOT NULL,
    CreatedBy TEXT DEFAULT 'System'
);

-- Seed Chart Data
DELETE FROM ChartData;
INSERT INTO ChartData (Category, Label, Value) VALUES ('Sales', 'Completed', 15.0);
INSERT INTO ChartData (Category, Label, Value) VALUES ('Sales', 'In Progress', 22.0);
INSERT INTO ChartData (Category, Label, Value) VALUES ('Sales', 'Pending', 8.0);
INSERT INTO ChartData (Category, Label, Value) VALUES ('Finance', 'Revenue', 105.0);
INSERT INTO ChartData (Category, Label, Value) VALUES ('Finance', 'Expences', 85.0);

-- Seed Tickets
DELETE FROM Tickets;
INSERT INTO Tickets (Id, Title, Status, StatusClass, AssignedTo) VALUES (1, 'Real DB: Fix Header', 'Active', 'bg-primary', 'Alice');
INSERT INTO Tickets (Id, Title, Status, StatusClass, AssignedTo) VALUES (2, 'Real DB: Add Sidebar', 'Pending', 'bg-warning', 'Bob');
INSERT INTO Tickets (Id, Title, Status, StatusClass, AssignedTo) VALUES (3, 'Real DB: Deploy Prod', 'Completed', 'bg-success', 'Admin');

-- Seed Warranty Data
DELETE FROM Warranty;
INSERT INTO Warranty (ProductName, CustomerName, WarrantyStatus, StartDate, EndDate, ClaimCount) VALUES 
    ('Laptop Pro X1', 'John Smith', 'Active', '2024-01-15', '2027-01-15', 0),
    ('Server Rack SR-500', 'TechCorp Inc', 'Active', '2023-06-20', '2026-06-20', 2),
    ('Monitor UHD 32"', 'Jane Doe', 'Expired', '2020-03-10', '2023-03-10', 1),
    ('Network Switch GX-24', 'DataFlow Ltd', 'Active', '2024-11-05', '2027-11-05', 0),
    ('Workstation WS-Pro', 'Creative Studio', 'Pending', '2025-01-01', '2028-01-01', 0),
    ('Printer LaserJet X', 'Office Solutions', 'Active', '2023-09-15', '2025-09-15', 3),
    ('Router Enterprise', 'NetCom Services', 'Expired', '2021-05-20', '2024-05-20', 0),
    ('Desktop Elite D5', 'Mike Johnson', 'Active', '2024-07-30', '2027-07-30', 1),
    ('Storage NAS 10TB', 'Archive Co', 'Active', '2024-02-14', '2029-02-14', 0),
    ('UPS Power 3000VA', 'Secure Systems', 'Pending', '2025-12-01', '2028-12-01', 0),
    ('Camera 4K PTZ', 'Security Plus', 'Active', '2023-10-10', '2026-10-10', 2),
    ('Tablet Pro 12"', 'Sarah Williams', 'Expired', '2019-08-05', '2022-08-05', 1),
    ('Keyboard Mech RGB', 'Gaming Hub', 'Active', '2024-04-12', '2026-04-12', 0);

-- Seed Estate Data
DELETE FROM Estate;
INSERT INTO Estate (PropertyAddress, PropertyType, EstateStatus, Price, AreaSqFt, ListingDate, AgentName) VALUES
    ('123 Main Street, Downtown', 'Residential', 'Available', 450000.00, 2500, '2024-12-01', 'Robert Brown'),
    ('456 Commerce Blvd, Business District', 'Commercial', 'Sold', 1200000.00, 5000, '2024-09-15', 'Emily Davis'),
    ('789 Industrial Way, Zone A', 'Industrial', 'Available', 850000.00, 10000, '2024-11-20', 'Michael Chen'),
    ('321 Park Avenue, Uptown', 'Residential', 'Pending', 675000.00, 3200, '2025-01-05', 'Sarah Johnson'),
    ('654 Market Street, Old Town', 'Commercial', 'Lease', 3500.00, 1800, '2024-10-01', 'David Wilson'),
    ('987 Tech Drive, Innovation Hub', 'Commercial', 'Available', 2100000.00, 8500, '2024-08-10', 'Lisa Anderson'),
    ('147 Riverside Lane, Suburbs', 'Residential', 'Sold', 325000.00, 1900, '2024-07-22', 'Robert Brown'),
    ('258 Ocean View Terrace', 'Residential', 'Available', 890000.00, 3800, '2025-01-15', 'Emily Davis'),
    ('369 Factory Road, Industrial Park', 'Industrial', 'Pending', 1500000.00, 15000, '2024-11-01', 'Michael Chen'),
    ('741 Shopping Center Plaza', 'Commercial', 'Available', 975000.00, 4200, '2024-12-10', 'Sarah Johnson'),
    ('852 Garden Street, Green Valley', 'Residential', 'Lease', 2200.00, 2100, '2024-09-05', 'David Wilson'),
    ('963 Business Park Way', 'Commercial', 'Sold', 1850000.00, 6700, '2024-06-30', 'Lisa Anderson');

