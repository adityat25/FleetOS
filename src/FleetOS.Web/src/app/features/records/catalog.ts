import { permission } from '../../core/access';
import type { ResourceKey } from '../../core/models/navigation.model';
import { column as c, options } from '../../shared/records';
import { billingRecords } from './catalog-billing';
import {
  datetime,
  field,
  memo,
  money,
  number,
  optional,
  reference,
  select,
  text,
} from './catalog-fields';
import { fleetRecords, vehicleTypes } from './catalog-fleet';
import { crewProfileFields, vehicleCrewRoles } from './crew-fields';
import type { Field, RecordConfig } from './models/record-catalog.model';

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
const expenseLabels = [...expenseType, { value: 10, label: 'Crew pay' }];
const customerType = options('Individual', 'Company', 'Broker', 'Transporter');

const primaryVehicle = reference('vehicleId', 'Primary vehicle', {
  resource: 'vehicles',
  labelKey: 'vehicleNumber',
  params: { towable: false },
});
const fuelVehicle = reference('vehicleId', 'Vehicle', {
  resource: 'vehicles',
  labelKey: 'vehicleNumber',
  params: { usesFuel: true },
});
const attachments = field('attachedVehicleIds', 'references', {
  label: 'Trailers and containers',
  wide: true,
  required: false,
  reference: {
    resource: 'vehicles',
    labelKey: 'vehicleNumber',
    params: { towable: true },
    initialItems: (row) => {
      const items = row['vehicleAttachments'];
      return Array.isArray(items)
        ? items.map((item) => ({ id: String(item.vehicleId), label: String(item.vehicleNumber) }))
        : [];
    },
  },
});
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
const odometer = (key: string, label = 'Odometer record', vehicleId?: string) =>
  reference(
    key,
    label,
    {
      resource: 'odometers',
      labelKey: 'odometerReading',
      params: vehicleId ? { vehicleId } : undefined,
    },
    false,
  );

const journeyFields = [
  customer,
  primaryVehicle,
  driver,
  route,
  text('sourceLocation', 250, 'Origin'),
  text('destinationLocation', 250, 'Destination'),
];
const tripFields: readonly Field[] = [
  money('freightAmount', 'Trip charge (₹)'),
  number('loadWeight', 'Cargo weight', {
    required: false,
    requiredWhen: (values) => values['weightUnit'] != null,
  }),
  {
    ...select('weightUnit', weightUnit, 'Cargo weight unit'),
    required: false,
    requiredWhen: (values) => values['loadWeight'] != null,
  },
  select('tripType', tripType),
  attachments,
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
  odometer('vehicleOdometerHistoryId'),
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
  'crew-members': {
    columns: [c('name', 'Name'), c('defaultRole', 'Default role', 'text', vehicleCrewRoles)],
    create: crewProfileFields,
  },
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
    create: [...journeyFields, datetime('bookingDate'), ...tripFields],
    edit: [...journeyFields, ...tripFields],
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
        fields: (row) => [
          datetime('actualStartDate', 'Start time'),
          odometer('startOdometerHistoryId', 'Start odometer record', String(row['vehicleId'])),
          field('useAssignedCrew', 'boolean', { label: 'Use the assigned vehicle crew', default: true }),
          field('crewMemberIds', 'references', {
            label: 'Crew who worked this trip',
            required: false,
            wide: true,
            when: (values) => values['useAssignedCrew'] === false,
            reference: { resource: 'crew-members', labelKey: 'name' },
          }),
        ],
      },
      {
        label: 'Complete trip',
        path: 'complete',
        applies: (row) => row['tripStatus'] === 2,
        fields: (row) => [
          datetime('actualEndDate', 'End time'),
          odometer('endOdometerHistoryId', 'End odometer record', String(row['vehicleId'])),
          number('actualDistanceKm', 'Distance travelled (km)'),
          number('actualFuelLiters', 'Fuel used (L)', {
            required: false,
            when: (_, row) => row?.['vehicleUsesFuel'] === true,
          }),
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
        key: 'crew',
        title: 'Trip crew',
        columns: [c('name', 'Name'), c('role', 'Role', 'text', vehicleCrewRoles)],
      },
      {
        key: 'vehicleAttachments',
        title: 'Trailer and container attachments',
        columns: [c('vehicleNumber', 'Vehicle'), c('vehicleType', 'Type', 'text', vehicleTypes)],
      },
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
      c('vehicleNumber', 'Vehicle'),
      c('fuelDate', 'Fuel date', 'datetime'),
      c('quantityLiters', 'Quantity (L)'),
      c('fuelStationName', 'Fuel station'),
      c('totalAmount', 'Total', 'money'),
    ],
    create: [trip, fuelVehicle, driver, ...fuelFields],
    edit: fuelFields,
  },
  expenses: {
    columns: [
      c('tripNumber', 'Trip'),
      c('expenseType', 'Category', 'text', expenseLabels),
      c('expenseDate', 'Expense date', 'datetime'),
      c('amount', 'Amount', 'money'),
      c('receiptNumber'),
    ],
    create: [trip, ...expenseFields],
    edit: expenseFields,
    canEdit: (row) => row['expenseType'] !== 10,
    canDelete: (row) => row['expenseType'] !== 10,
    write: permission.billing,
  },
  customers: {
    archivable: true,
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
    archivable: true,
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
