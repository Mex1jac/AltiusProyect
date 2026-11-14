export interface CatalogProduct {
  id: number;
  categoryId: number;
  sku: string;
  name: string;
  description: string | null;
  unit: string;
  unitPrice: number;
  currency: string;
  isActive: boolean;
  elevatorModelId: number | null;
}

export interface ElevatorOptions {
  persons: number[];
  minFloors: number;
  maxFloors: number;
}

export interface PublicQuoteLine {
  productId: number;
  quantity: number;
  persons?: number;
  floors?: number;
}

export interface PublicQuoteRequest {
  customerName: string;
  email: string | null;
  phone: string | null;
  lines: PublicQuoteLine[];
}

export interface PublicQuoteRequestAccepted {
  quoteNumber: string;
}

const apiBaseUrl = (import.meta.env.VITE_API_BASE_URL ?? 'http://localhost:5077').replace(/\/+$/, '');

async function throwForResponse(response: Response): Promise<void> {
  if (response.ok) return;

  const problem = await response.json().catch(() => null) as { title?: string } | null;
  throw new Error(problem?.title ?? 'No fue posible completar la solicitud. Intenta de nuevo.');
}

export async function getCatalogProducts(signal?: AbortSignal): Promise<CatalogProduct[]> {
  const response = await fetch(`${apiBaseUrl}/api/catalog/products`, { signal });
  await throwForResponse(response);
  return response.json() as Promise<CatalogProduct[]>;
}

export async function getElevatorOptions(
  modelId: number,
  signal?: AbortSignal,
): Promise<ElevatorOptions> {
  const response = await fetch(`${apiBaseUrl}/api/catalog/elevator-models/${modelId}/options`, { signal });
  await throwForResponse(response);
  return response.json() as Promise<ElevatorOptions>;
}

export async function submitPublicQuoteRequest(
  request: PublicQuoteRequest,
): Promise<PublicQuoteRequestAccepted> {
  const response = await fetch(`${apiBaseUrl}/api/quotes/requests`, {
    method: 'POST',
    headers: { 'Content-Type': 'application/json' },
    body: JSON.stringify(request),
  });
  await throwForResponse(response);
  return response.json() as Promise<PublicQuoteRequestAccepted>;
}
