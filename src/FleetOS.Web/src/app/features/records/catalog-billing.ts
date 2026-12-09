import { permission } from '../../core/access';
import type { Option } from '../../shared/models/records.model';
import { column as c, options } from '../../shared/records';
import { date, memo, money, number, optional, reference, select, text } from './catalog-fields';
import type { RecordConfig } from './models/record-catalog.model';

const invoiceStatus = options(
  'Draft',
  'Generated',
  'Partially paid',
  'Paid',
  'Cancelled',
  'Overdue',
);
const loanStatus = options('Active', 'Closed', 'Defaulted', 'Cancelled');
const emiStatus = options('Pending', 'Paid', 'Partially paid', 'Overdue');
const write = permission.billing;
const customer = reference('customerId', 'Customer', {
  resource: 'customers',
  labelKey: 'customerName',
  billingLookup: 'customers',
  includeArchived: true,
});
const trip = reference('tripId', 'Completed trip', {
  resource: 'trips',
  labelKey: 'tripNumber',
  billingLookup: 'completed-trips',
});
const payment = reference('paymentId', 'Payment', {
  resource: 'payments',
  labelKey: 'paymentNumber',
});
const invoice = reference('invoiceId', 'Invoice', {
  resource: 'invoices',
  labelKey: 'invoiceNumber',
});
const vehicle = reference('vehicleId', 'Vehicle', {
  resource: 'vehicles',
  labelKey: 'vehicleNumber',
  billingLookup: 'vehicles',
});
const loan = reference('vehicleLoanId', 'Vehicle loan', {
  resource: 'loans',
  labelKey: 'loanProvider',
});

const invoiceFields = [
  date('dueDate'),
  money('freightAmount', 'Freight (₹)'),
  money('gstAmount', 'GST (₹)', { default: 0 }),
  memo(),
];
const allocationFields = [money('allocatedAmount', 'Allocated amount (₹)', { min: 0.01 }), memo()];
const loanFields = [
  text('loanProvider', 250),
  money('loanAmount', 'Principal (₹)', { min: 0.01 }),
  number('interestRate', 'Interest rate (%)'),
  number('tenureMonths', 'Term (months)', { min: 1, step: 1 }),
  money('emiAmount', 'Installment amount (₹)', { min: 0.01 }),
  date('loanStartDate', 'Loan starts'),
  date('loanEndDate', 'Loan ends'),
];
const installmentSchedule = [
  date('dueDate'),
  money('emiAmount', 'Scheduled amount (₹)', { min: 0.01 }),
];

export function billingRecords(paymentMode: readonly Option[]) {
  const paymentFields = [
    date('paymentDate'),
    select('paymentMode', paymentMode),
    optional('referenceNumber'),
    memo(),
  ];
  return {
    invoices: {
      columns: [
        c('invoiceNumber', 'Invoice'),
        c('customerName', 'Customer'),
        c('dueDate', 'Due date', 'date'),
        c('totalAmount', 'Total', 'money'),
        c('outstandingAmount', 'Outstanding', 'money'),
        c('status', 'Status', 'badge', invoiceStatus),
      ],
      create: [trip, customer, date('invoiceDate'), ...invoiceFields],
      edit: invoiceFields,
      write,
      extras: [
        c('paidAmount', 'Paid', 'money'),
        c('postedAdjustmentTotal', 'Posted adjustments', 'money'),
        c('creditBalance', 'Credit balance', 'money'),
      ],
      actions: [
        {
          label: 'Issue invoice',
          path: 'issue',
          applies: (row) => !row['issuedAt'] && (row['status'] === 1 || row['status'] === 6),
          fields: [],
        },
      ],
      canEdit: (row) => row['status'] !== 4,
      canDelete: (row) => row['status'] === 1,
      collections: [
        {
          key: 'paymentAllocations',
          title: 'Payment allocations',
          columns: [
            c('paymentNumber', 'Payment'),
            c('allocatedAmount', 'Allocated', 'money'),
            c('remarks'),
          ],
        },
      ],
    },
    payments: {
      columns: [
        c('paymentNumber', 'Payment'),
        c('customerName', 'Customer'),
        c('paymentDate', 'Date', 'date'),
        c('totalAmount', 'Total', 'money'),
        c('unallocatedAmount', 'Unallocated', 'money'),
        c('paymentMode', 'Mode', 'text', paymentMode),
      ],
      create: [customer, money('totalAmount', 'Amount (₹)', { min: 0.01 }), ...paymentFields],
      edit: paymentFields,
      write,
      extras: [c('allocatedAmount', 'Allocated', 'money')],
    },
    allocations: {
      columns: [
        c('paymentNumber', 'Payment'),
        c('invoiceNumber', 'Invoice'),
        c('allocatedAmount', 'Allocated', 'money'),
        c('remarks'),
      ],
      create: [payment, invoice, ...allocationFields],
      edit: allocationFields,
      write,
    },
    loans: {
      columns: [
        c('loanProvider', 'Lender'),
        c('vehicleNumber', 'Vehicle'),
        c('loanAmount', 'Principal', 'money'),
        c('emiAmount', 'Installment', 'money'),
        c('loanEndDate', 'Ends', 'date'),
        c('status', 'Status', 'badge', loanStatus),
      ],
      create: [vehicle, ...loanFields],
      edit: loanFields,
      write,
      actions: [
        { label: 'Change status', path: 'change-status', fields: [select('status', loanStatus)] },
      ],
    },
    installments: {
      columns: [
        c('installmentNumber', 'Installment'),
        c('dueDate', 'Due', 'date'),
        c('emiAmount', 'Scheduled', 'money'),
        c('paidAmount', 'Paid', 'money'),
        c('status', 'Status', 'badge', emiStatus),
      ],
      create: [
        loan,
        number('installmentNumber', undefined, { min: 1, step: 1 }),
        ...installmentSchedule,
      ],
      edit: installmentSchedule,
      canEdit: (row) => row['status'] === 1 || row['status'] === 4,
      write,
      actions: [
        {
          label: 'Record payment',
          path: 'mark-paid',
          applies: (row) => row['status'] !== 2,
          fields: [
            date('paidDate', 'Payment date'),
            money('paidAmount', 'Paid amount (₹)', { min: 0.01 }),
            money('penaltyAmount', 'Penalty (₹)', { default: 0 }),
            optional('paymentReferenceNo', 100, 'Payment reference'),
          ],
        },
      ],
    },
  } satisfies Record<string, RecordConfig>;
}
