import { column as c, options } from '../../shared/records';
import {
  date,
  datetime,
  flag,
  memo,
  money,
  number,
  optional,
  reference,
  select,
  text,
} from './catalog-fields';
import type { Field, RecordConfig } from './models/record-catalog.model';

export const vehicleTypes = options('Truck', 'Van', 'Pickup', 'Car', 'Bus', 'Trailer', 'Container');

export const vehicleStatus = options(
  'Available',
  'On trip',
  'Under maintenance',
  'Breakdown',
  'Inactive',
  'Sold',
);
export const driverStatus = options('Available', 'On trip', 'Inactive', 'On leave', 'Terminated');
const ownership = options('Owned', 'Attached', 'Leased');
const fuelType = options('Diesel', 'Petrol', 'CNG', 'LNG', 'Electric');
const categories = options(
  'Light commercial vehicle',
  'Medium commercial vehicle',
  'Heavy commercial vehicle',
  'Trailer',
  'Container',
  'Tanker',
  'Tipper',
  'Refrigerated truck',
).filter((category) => category.value !== 4 && category.value !== 5);
const vehicleDocument = options(
  'Insurance',
  'Fitness',
  'Permit',
  'PUC',
  'Road tax',
  'Registration certificate',
  'National permit',
);
const driverDocument = options('Driving licence', 'Aadhaar', 'PAN', 'Medical certificate');
const readingSource = options('Trip start', 'Trip end', 'Fuel entry', 'Service', 'Manual', 'GPS');
export const serviceTypes = options(
  'General service',
  'Engine service',
  'Oil change',
  'Tyre replacement',
  'Brake service',
  'Battery replacement',
  'Breakdown repair',
);
const breakdownType = options(
  'Mechanical',
  'Electrical',
  'Tyre',
  'Battery',
  'Engine',
  'Accident',
  'Other',
);
const boolCurrent = c('isCurrent', 'Current');
const vehicle = reference('vehicleId', 'Vehicle', {
  resource: 'vehicles',
  labelKey: 'vehicleNumber',
});
const poweredVehicle = reference('vehicleId', 'Powered vehicle', {
  resource: 'vehicles',
  labelKey: 'vehicleNumber',
  params: { towable: false },
});
const isTowable = (type: unknown) => type === 6 || type === 7;
const driver = reference('driverId', 'Driver', { resource: 'drivers', labelKey: 'driverName' });
const documentFields = [
  text('documentNumber', 100),
  date('issueDate'),
  date('expiryDate'),
  { ...optional('documentFilePath', 1000, 'Document location'), wide: true },
];
const vehicleFields: readonly Field[] = [
  text('vehicleNumber', 50),
  select('vehicleType', vehicleTypes, 'Vehicle type'),
  { ...optional('registrationNumber', 50), requiredWhen: (values) => values['vehicleType'] === 1 },
  optional('chassisNumber', 100, 'VIN or chassis number'),
  {
    ...optional('engineNumber', 100),
    when: (values, row) => !isTowable(values['vehicleType']) || !!row?.['engineNumber'],
  },
  text('manufacturer', 100),
  text('model', 100),
  optional('engineVariant', 100, 'Engine variant'),
  optional('operatingProfile', 100, 'Operating profile'),
  number('manufacturingYear', undefined, { min: 1990, step: 1 }),
  select('ownershipType', ownership, 'Ownership'),
  {
    ...select('fuelType', fuelType),
    required: false,
    when: (values, row) => !isTowable(values['vehicleType']) || !!row?.['fuelType'],
  },
  {
    ...select('vehicleCategory', categories, 'Vehicle category'),
    required: false,
    when: (values) => values['vehicleType'] === 1,
  },
  number('capacityTon', 'Payload capacity (t)', {
    required: false,
    min: 0.01,
    requiredWhen: (values) => values['vehicleType'] === 1,
    when: (values, row) =>
      !!row?.['capacityTon'] || (values['vehicleType'] !== 4 && values['vehicleType'] !== 5),
  }),
  number('seatCapacity', 'Seat capacity', {
    required: false,
    min: 1,
    step: 1,
    when: (values) => !isTowable(values['vehicleType']),
  }),
  date('purchaseDate', undefined, false),
  money('purchasePrice', 'Purchase price (₹)', { default: 0 }),
];
const driverIdentity = [
  text('driverName', 200, 'Full name'),
  text('phoneNumber', 20, 'Phone number'),
  money('salary', 'Salary (₹)', { default: 0 }),
];
const driverContact = [
  optional('alternatePhoneNumber', 20),
  date('dateOfBirth', 'Date of birth', false),
  optional('emergencyContactName', 200),
  optional('emergencyContactNumber', 20),
  memo('address', 500),
];
const readingFields = [
  datetime('readingDate'),
  number('odometerReading', 'Reading (km)', { step: 1 }),
  select('sourceType', readingSource, 'Source'),
  memo('remarks', 500),
];
const serviceFields = [
  reference(
    'vehicleOdometerHistoryId',
    'Odometer record',
    { resource: 'odometers', labelKey: 'odometerReading', filterBy: 'vehicleId' },
    false,
  ),
  datetime('serviceDate'),
  select('serviceType', serviceTypes),
  optional('vendorName', 250),
  money('serviceCost', 'Service cost (₹)', { default: 0 }),
  date('nextServiceDate', 'Scheduled service date', false),
  number('nextServiceKm', 'Absolute target odometer (km)', { required: false, step: 1 }),
  optional('invoiceNumber', 100),
  memo('description', 1000),
  memo(),
];
const breakdownFields = [
  reference('tripId', 'Trip', { resource: 'trips', labelKey: 'tripNumber' }, false),
  select('breakdownType', breakdownType, 'Incident type'),
  datetime('breakdownDate'),
  optional('location', 300),
  money('repairCost', 'Repair cost (₹)', { default: 0 }),
  number('downtimeHours', 'Downtime (hours)', { default: 0 }),
  memo('reason', 1000),
  memo(),
];

export const fleetRecords = {
  vehicles: {
    archivable: true,
    columns: [
      c('vehicleNumber', 'Vehicle'),
      c('vehicleType', 'Type', 'text', vehicleTypes),
      c('registrationNumber', 'Registration'),
      c('manufacturer'),
      c('model'),
      c('ownershipType', 'Ownership', 'text', ownership),
      c('status', 'Status', 'badge', vehicleStatus),
    ],
    create: vehicleFields,
    edit: vehicleFields,
  },
  drivers: {
    archivable: true,
    columns: [
      c('driverName', 'Driver'),
      c('driverCode', 'Code'),
      c('phoneNumber', 'Phone'),
      c('joiningDate', 'Joined', 'date'),
      c('driverStatus', 'Status', 'badge', driverStatus),
    ],
    create: [text('driverCode', 50), ...driverIdentity, date('joiningDate')],
    edit: [...driverIdentity, ...driverContact],
  },
  assignments: {
    columns: [
      c('driverName', 'Driver'),
      c('vehicleNumber', 'Vehicle'),
      c('assignedDate', 'Assigned', 'datetime'),
      c('releasedDate', 'Released', 'datetime'),
      boolCurrent,
    ],
    create: [driver, poweredVehicle, datetime('assignedDate'), memo()],
    edit: [datetime('releasedDate', undefined, false), memo()],
  },
  odometers: {
    columns: [
      c('vehicleNumber', 'Vehicle'),
      c('odometerReading', 'Reading (km)'),
      c('readingDate', 'Recorded', 'datetime'),
      c('sourceType', 'Source', 'text', readingSource),
    ],
    create: [vehicle, ...readingFields],
    edit: readingFields,
  },
  'vehicle-documents': documents(vehicle, 'vehicleNumber', 'Vehicle', vehicleDocument),
  'driver-documents': documents(driver, 'driverName', 'Driver', driverDocument),
  service: {
    columns: [
      c('vehicleNumber', 'Vehicle'),
      c('serviceType', 'Service', 'text', serviceTypes),
      c('serviceDate', 'Serviced', 'date'),
      c('vendorName', 'Vendor'),
      c('nextServiceDate', 'Next service', 'date'),
      c('isServiceDue', 'Due'),
    ],
    create: [vehicle, ...serviceFields],
    edit: serviceFields,
  },
  breakdowns: {
    columns: [
      c('vehicleNumber', 'Vehicle'),
      c('breakdownType', 'Incident type', 'text', breakdownType),
      c('breakdownDate', 'Reported', 'datetime'),
      c('location'),
      c('downtimeHours', 'Downtime (hours)'),
    ],
    create: [vehicle, ...breakdownFields],
    edit: breakdownFields,
  },
} satisfies Record<string, RecordConfig>;

function documents(
  asset: typeof vehicle,
  assetLabel: string,
  title: string,
  types: ReturnType<typeof options>,
): RecordConfig {
  const fields = [asset, select('documentType', types), ...documentFields];
  return {
    columns: [
      c('documentNumber', 'Document'),
      c(assetLabel, title),
      c('documentType', 'Type', 'text', types),
      c('expiryDate', 'Expires', 'date'),
      c('isExpired', 'Expired'),
      boolCurrent,
    ],
    create: fields,
    edit: [...documentFields, flag('isCurrent', 'Current document')],
  };
}
