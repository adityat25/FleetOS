import type { reportLinks } from '../report-links';

export type Report = (typeof reportLinks)[number];
export type ReportResponse = object | readonly object[];
