export type QuoteStatus =
  | 'draft'
  | 'sent'
  | 'accepted'
  | 'rejected'
  | 'expired'
  | 'superseded';

export interface QuoteSummary {
  id: number;
  number: string;
  version: number;
  status: QuoteStatus;
  customerName: string;
  customerEmail: string | null;
  customerPhone: string | null;
  total: number;
  currency: string;
  createdAt: string;
  sentAt: string | null;
  itemCount: number;
}

export interface QuotePage {
  items: QuoteSummary[];
  page: number;
  pageSize: number;
  totalCount: number;
  totalPages: number;
}

export interface QuoteItem {
  itemId: number | null;
  productId: number | null;
  sku: string | null;
  name: string;
  description: string | null;
  quantity: number;
  unitPrice: number;
  taxRate: number;
  subtotal: number;
  taxAmount: number;
  total: number;
  elevatorPersons: number | null;
  elevatorStops: number | null;
}

export interface QuoteHistoryEntry {
  fromStatus: string | null;
  toStatus: string;
  createdAt: string;
  note: string | null;
}

export interface QuoteDetail {
  id: number;
  number: string;
  version: number;
  status: QuoteStatus;
  customerName: string;
  customerEmail: string | null;
  customerPhone: string | null;
  customerAddress: string | null;
  currency: string;
  validUntil: string | null;
  notes: string | null;
  subtotal: number;
  taxAmount: number;
  total: number;
  createdAt: string;
  sentAt: string | null;
  items: QuoteItem[];
  history: QuoteHistoryEntry[];
}

export interface UpdateQuoteLine {
  itemId: number;
  quantity: number;
  unitPrice: number;
}

export interface QuotePdf {
  blob: Blob;
  fileName: string;
}

export class AdminApiError extends Error {
  readonly status: number;

  constructor(status: number, message: string) {
    super(message);
    this.name = 'AdminApiError';
    this.status = status;
  }
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5077').replace(/\/+$/, '');

function defaultMessage(status: number): string {
  switch (status) {
    case 401:
      return 'La clave administrativa no es válida.';
    case 404:
      return 'No encontramos la cotización solicitada.';
    case 409:
      return 'La cotización ya no se puede modificar porque no está en borrador.';
    case 503:
      return 'La administración no está configurada en el servidor.';
    default:
      return 'No fue posible completar la operación. Intenta de nuevo.';
  }
}

async function throwForResponse(response: Response): Promise<void> {
  if (response.ok) return;

  const problem = await response.json().catch(() => null) as { title?: string } | null;
  throw new AdminApiError(response.status, problem?.title ?? defaultMessage(response.status));
}

function adminHeaders(apiKey: string): HeadersInit {
  return {
    'X-Admin-Api-Key': apiKey,
    Accept: 'application/json',
  };
}

function buildQuery(params: Record<string, string | number | undefined>): string {
  const query = new URLSearchParams();
  for (const [key, value] of Object.entries(params)) {
    if (value !== undefined && value !== '') {
      query.set(key, String(value));
    }
  }
  const text = query.toString();
  return text ? `?${text}` : '';
}

export async function listQuotes(
  options: {
    apiKey: string;
    status?: string;
    search?: string;
    page?: number;
    pageSize?: number;
    signal?: AbortSignal;
  },
): Promise<QuotePage> {
  const query = buildQuery({
    status: options.status,
    search: options.search,
    page: options.page,
    pageSize: options.pageSize,
  });
  const response = await fetch(`${apiBaseUrl}/api/quotes${query}`, {
    headers: adminHeaders(options.apiKey),
    signal: options.signal,
  });
  await throwForResponse(response);
  return response.json() as Promise<QuotePage>;
}

export async function getQuote(
  quoteId: number,
  version: number,
  apiKey: string,
  signal?: AbortSignal,
): Promise<QuoteDetail> {
  const response = await fetch(`${apiBaseUrl}/api/quotes/${quoteId}?version=${version}`, {
    headers: adminHeaders(apiKey),
    signal,
  });
  await throwForResponse(response);
  return response.json() as Promise<QuoteDetail>;
}

export async function updateQuoteLines(
  quoteId: number,
  version: number,
  lines: UpdateQuoteLine[],
  apiKey: string,
): Promise<QuoteDetail> {
  const response = await fetch(`${apiBaseUrl}/api/quotes/${quoteId}/versions/${version}/lines`, {
    method: 'PUT',
    headers: {
      ...adminHeaders(apiKey),
      'Content-Type': 'application/json',
    },
    body: JSON.stringify({ lines }),
  });
  await throwForResponse(response);
  return response.json() as Promise<QuoteDetail>;
}

function fileNameFromHeader(header: string | null, fallback: string): string {
  if (!header) return fallback;

  const encoded = /filename\*=UTF-8''([^;]+)/i.exec(header);
  if (encoded?.[1]) {
    try {
      return decodeURIComponent(encoded[1]);
    } catch {
      return fallback;
    }
  }

  const plain = /filename="?([^";]+)"?/i.exec(header);
  return plain?.[1] ?? fallback;
}

export async function downloadQuotePdf(
  quoteId: number,
  version: number,
  apiKey: string,
): Promise<QuotePdf> {
  const response = await fetch(`${apiBaseUrl}/api/quotes/${quoteId}/versions/${version}/pdf`, {
    headers: {
      'X-Admin-Api-Key': apiKey,
      Accept: 'application/pdf',
    },
  });

  if (!response.ok) {
    await throwForResponse(response);
  }

  const blob = await response.blob();
  return {
    blob,
    fileName: fileNameFromHeader(response.headers.get('Content-Disposition'), `cotizacion-${quoteId}-v${version}.pdf`),
  };
}
