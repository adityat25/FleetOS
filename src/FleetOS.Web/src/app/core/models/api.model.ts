export interface Result<T> {
  success: boolean;
  status: number;
  message: string;
  data: T;
}

export interface Page<T> {
  items: readonly T[];
  pageNumber: number;
  pageSize: number;
  totalRecords: number;
  totalPages: number;
}

export interface ApiError {
  message: string;
  fields: Readonly<Record<string, readonly string[]>>;
}

export interface ApiErrorBody {
  message?: string;
  errors?: string[] | Record<string, string[]>;
}
