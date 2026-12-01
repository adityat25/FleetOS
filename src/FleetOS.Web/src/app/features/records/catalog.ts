import { permission } from '../../core/access';
import { ResourceKey } from '../../core/navigation';
import { column as c, options } from '../../shared/records';
import { billingRecords } from './catalog-billing';
import { fleetRecords } from './catalog-fleet';
import {
  datetime,
  field,
  memo,
  money,
  number,
  optional,
  RecordConfig,
  reference,
  select,
  text,
} from './catalog-types';

export const tripStatus = options('Planned', 'In transit', 'Completed', 'Cancelled');
export const weightUnit = options('Kilograms', 'Tonnes');
export const paymentMode = options('Cash', 'Bank transfer', 'Cheque', 'UPI', 'NEFT', 'RTGS');
const tripType = options('One way', 'Round trip');
const expenseType = options(
  'Toll',
  'Driver allowance',
  'Fuel',
  'Loading charges',
  'Unloading charges',
  'Repair',
  'Parking',
  'Fine',
  'Miscellaneous',
);
const customerType = options('Individual', 'Company', 'Broker', 'Transporter');

const truck = reference('truckId', 'Truck', { resource: 'trucks', labelKey: 'truckNumber' });
const driver = reference('driverId', 'Driver', { resource: 'drivers', labelKey: 'driverName' });
const customer = reference('customerId', 'Customer', {
  resource: 'customers',
  labelKey: 'customerName',
});
const trip = reference('tripId', 'Trip', {
  resource: 'trips',
  labelKey: 'tripNumber',
  billingLookup: 'trips',
});
const route = reference(
  'routeId',
  'Saved route',
  { resource: 'routes', labelKey: 'routeCode', labelFromRecord: 'routeCode' },
  false,
);
const odometer = (key: string, label = 'Odometer record') =>
  reference(key, label, { resource: 'odometers', labelKey: 'odometerReading' }, false);

const tripFields = [
  customer,
  truck,
  driver,
  route,
  text('sourceLocation', 250, 'Origin'),
  text('destinationLocation', 250, 'Destination'),
  money('freightAmount', 'Freight amount (₹)'),
  number('loadWeight'),
  select('weightUnit', weightUnit),
  select('tripType', tripType),
  memo('remarks', 500),
];
const customerFields = [
  text('customerName', 200),
  optional('contactPerson'),
  optional('phoneNumber'),
  field('email', 'email', { required: false, max: 254 }),
  optional('gstNumber', undefined, 'GST number'),
  optional('panNumber', undefined, 'PAN number'),
  optional('address', 500),
  optional('city'),
  optional('state'),
  optional('pincode', undefined, 'PIN code'),
  number('paymentTermsInDays', 'Payment terms (days)', { step: 1, default: 0 }),
  money('creditLimit', 'Credit limit (₹)', { default: 0 }),
  memo('notes'),
];
const routeFields = [
  text('sourceLocation', 250, 'Origin'),
  text('destinationLocation', 250, 'Destination'),
  number('distanceKm', 'Distance (km)', { min: 0.01 }),
];
const fuelFields = [
  odometer('truckOdometerHistoryId'),
  datetime('fuelDate'),
  optional('fuelStationName', 250),
  optional('fuelStationLocation'),
  number('quantityLiters', 'Quantity (L)', { min: 0.01 }),
  money('ratePerLiter', 'Rate per litre (₹)'),
  select('paymentMode', paymentMode),
  optional('referenceNumber', 100),
  memo('remarks', 500),
];
const expenseFields = [
  select('expenseType', expenseType),
  datetime('expenseDate'),
  money('amount', 'Amount (₹)', { min: 0.01 }),
  optional('receiptNumber', 100),
  memo('description', 500),
];

export const catalog: Record<ResourceKey, RecordConfig> = {
  ...fleetRecords,
  ...billingRecords(paymentMode),
  trips: {
    columns: [
      c('tripNumber'),
      c('customerName', 'Customer'),
      c('sourceLocation', 'Origin'),
      c('destinationLocation', 'Destination'),
      c('tripStatus', 'Status', 'badge', tripStatus),
      c('bookingDate', 'Booked', 'date'),
    ],
    create: [...tripFields.slice(0, 6), datetime('bookingDate'), ...tripFields.slice(6)],
    edit: tripFields,
    extras: [
      c('actualStartDate', 'Started', 'datetime'),
      c('actualEndDate', 'Completed', 'datetime'),
      c('actualDistanceKm', 'Distance travelled (km)'),
      c('actualFuelLiters', 'Fuel used (L)'),
      c('advanceAmount', 'Advance', 'money'),
      c('balanceAmount', 'Balance', 'money'),
      c('totalExpense', 'Expense', 'money'),
      c('netProfit', 'Net profit', 'money'),
    ],
    canEdit: (row) => row['tripStatus'] === 1,
    canDelete: (row) => row['tripStatus'] === 1,
    actions: [
      {
        label: 'Start trip',
        path: 'start',
        applies: (row) => row['tripStatus'] === 1,
        fields: [
          datetime('actualStartDate', 'Start time'),
          odometer('startOdometerHistoryId', 'Start odometer record'),
        ],
      },
      {
        label: 'Complete trip',
        path: 'complete',
        applies: (row) => row['tripStatus'] === 2,
        fields: [
          datetime('actualEndDate', 'End time'),
          odometer('endOdometerHistoryId', 'End odometer record'),
          number('actualDistanceKm', 'Distance travelled (km)'),
          number('actualFuelLiters', 'Fuel used (L)'),
          number('actualTravelHours', 'Travel time (hours)'),
          money('actualTollAmount', 'Tolls (₹)', { default: 0 }),
        ],
      },
      {
        label: 'Record advance',
        path: 'advance',
        fields: [money('amount', 'Advance amount (₹)', { min: 0.01 })],
      },
      {
        label: 'Cancel trip',
        path: 'cancel',
        applies: (row) => row['tripStatus'] !== 3 && row['tripStatus'] !== 4,
        fields: [memo('remarks', 500)],
      },
    ],
    collections: [
      {
        key: 'statusHistories',
        title: 'Status history',
        columns: [
          c('tripStatus', 'Status', 'badge', tripStatus),
          c('statusDate', 'Updated', 'datetime'),
          c('remarks'),
        ],
      },
    ],
  },
  fuel: {
    columns: [
      c('tripNumber', 'Trip'),
      c('truckNumber', 'Truck'),
      c('fuelDate', 'Fuel date', 'datetime'),
      c('quantityLiters', 'Quantity (L)'),
      c('fuelStationName', 'Fuel station'),
      c('totalAmount', 'Total', 'money'),
    ],
    create: [trip, truck, driver, ...fuelFields],
    edit: fuelFields,
  },
  expenses: {
    columns: [
      c('tripNumber', 'Trip'),
      c('expenseType', 'Category', 'text', expenseType),
      c('expenseDate', 'Expense date', 'datetime'),
      c('amount', 'Amount', 'money'),
      c('receiptNumber'),
    ],
    create: [trip, ...expenseFields],
    edit: expenseFields,
    write: permission.billing,
  },
  customers: {
    columns: [
      c('customerName', 'Customer'),
      c('customerCode', 'Code'),
      c('customerType', 'Type', 'text', customerType),
      c('contactPerson'),
      c('email'),
      c('phoneNumber', 'Phone'),
    ],
    create: [text('customerCode', 50), select('customerType', customerType), ...customerFields],
    edit: customerFields,
  },
  routes: {
    columns: [
      c('routeCode', 'Route'),
      c('sourceLocation', 'Origin'),
      c('destinationLocation', 'Destination'),
      c('distanceKm', 'Distance (km)'),
    ],
    create: [text('routeCode', 50), ...routeFields],
    edit: routeFields,
  },
};
