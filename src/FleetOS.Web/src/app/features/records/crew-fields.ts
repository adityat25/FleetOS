import { options } from '../../shared/records';
import { date, money, select, text } from './catalog-fields';

export const vehicleCrewRoles = options('Driver', 'Conductor', 'Cleaner');
export const crewPayBases = options('Daily', 'Per trip', 'Monthly');

export const crewProfileFields = [
  text('name', 150, 'Full name'),
  select('defaultRole', vehicleCrewRoles.slice(1), 'Default role'),
];

export const crewRateFields = [
  select('payBasis', crewPayBases, 'Pay basis'),
  money('amount', 'Pay amount (₹)'),
  date('effectiveFrom', 'Effective from'),
];
