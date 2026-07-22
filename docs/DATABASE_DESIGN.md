Main Entities

Truck

Id
RegistrationNumber
Model
Manufacturer
PurchaseDate
Capacity
CurrentOdometer
Status

Driver

Id
Name
LicenseNumber
JoiningDate
Salary
Phone

Route

Id
Source
Destination
Distance

Customer

Id
Name
ContactPerson
PaymentTerms

Trip 

Id
TruckId
DriverId
RouteId
CustomerId
StartDate
EndDate
Distance
Revenue
LoadWeight

TripExpense

Id
TripId
ExpenseType
Amount

FuelEntry

Id
TripId
Liters
Cost

ServiceHistory

Id
TruckId
ServiceType
Date
Cost
Description
EMI
Id
TruckId
MonthlyAmount
RemainingAmount

Payment
Id
TripId
PaidAmount
PendingAmount
PaymentDate