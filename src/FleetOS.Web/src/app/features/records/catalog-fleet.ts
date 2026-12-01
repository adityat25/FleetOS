import { column as c, options } from '../../shared/records';
import {
  date,
  datetime,
  flag,
  memo,
  money,
  number,
  optional,
  RecordConfig,
  reference,
  select,
  text,
} from './catalog-types';

export const truckStatus = options(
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
);
const truckDocument = options(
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
const serviceType = options(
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
const truck = reference('truckId', 'Truck', { resource: 'trucks', labelKey: 'truckNumber' });
const driver = reference('driverId', 'Driver', { resource: 'drivers', labelKey: 'driverName' });
const documentFields = [
  text('documentNumber', 100),
  date('issueDate'),
  date('expiryDate'),
  { ...optional('documentFilePath', 1000, 'Document location'), wide: true },
];
const truckFields = [
  text('truckNumber', 50),
  text('registrationNumber', 50),
  text('chassisNumber', 100),
  text('engineNumber', 100),
  text('manufacturer', 100),
  text('model', 100),
  number('manufacturingYear', undefined, { min: 1900, step: 1 }),
  select('ownershipType', ownership, 'Ownership'),
  select('fuelType', fuelType),
  select('truckCategory', categories, 'Category'),
  number('capacityTon', 'Capacity (t)'),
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
    'truckOdometerHistoryId',
    'Odometer record',
    { resource: 'odometers', labelKey: 'odometerReading' },
    false,
  ),
  datetime('serviceDate'),
  select('serviceType', serviceType),
  optional('vendorName', 250),
  money('serviceCost', 'Service cost (₹)', { default: 0 }),
  date('nextServiceDate', undefined, false),
  number('nextServiceKm', 'Next service (km)', { required: false, step: 1 }),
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
  trucks: {
    columns: [
      c('truckNumber', 'Truck'),
      c('registrationNumber', 'Registration'),
      c('manufacturer'),
      c('model'),
      c('ownershipType', 'Ownership', 'text', ownership),
      c('status', 'Status', 'badge', truckStatus),
    ],
    create: truckFields,
    edit: truckFields,
  },
  drivers: {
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
      c('truckNumber', 'Truck'),
      c('assignedDate', 'Assigned', 'datetime'),
      c('releasedDate', 'Released', 'datetime'),
      boolCurrent,
    ],
    create: [driver, truck, datetime('assignedDate'), memo()],
    edit: [datetime('releasedDate', undefined, false), memo()],
  },
  odometers: {
    columns: [
      c('truckNumber', 'Truck'),
      c('odometerReading', 'Reading (km)'),
      c('readingDate', 'Recorded', 'datetime'),
      c('sourceType', 'Source', 'text', readingSource),
    ],
    create: [truck, ...readingFields],
    edit: readingFields,
  },
  'truck-documents': documents(truck, 'truckNumber', 'Truck', truckDocument),
  'driver-documents': documents(driver, 'driverName', 'Driver', driverDocument),
  service: {
    columns: [
      c('truckNumber', 'Truck'),
      c('serviceType', 'Service', 'text', serviceType),
      c('serviceDate', 'Serviced', 'date'),
      c('vendorName', 'Vendor'),
      c('nextServiceDate', 'Next service', 'date'),
      c('isServiceDue', 'Due'),
    ],
    create: [truck, ...serviceFields],
    edit: serviceFields,
  },
  breakdowns: {
    columns: [
      c('truckNumber', 'Truck'),
      c('breakdownType', 'Incident type', 'text', breakdownType),
      c('breakdownDate', 'Reported', 'datetime'),
      c('location'),
      c('downtimeHours', 'Downtime (hours)'),
    ],
    create: [truck, ...breakdownFields],
    edit: breakdownFields,
  },
} satisfies Record<string, RecordConfig>;

function documents(
  asset: typeof truck,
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
