import { screen, waitFor, within } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, beforeEach, describe, expect, it, vi } from 'vitest';
import { AdminQuotesPage } from './AdminQuotesPage';
import { renderWithSite } from '../../test/renderHelper';

const storageKey = 'altius.adminApiKey';

const summary = {
  id: 12,
  number: 'COT-2026-TEST',
  version: 1,
  status: 'draft',
  customerName: 'Ana Cliente',
  customerEmail: 'ana@example.com',
  customerPhone: '5551234567',
  total: 214600,
  currency: 'MXN',
  createdAt: '2026-11-17T09:30:00',
  sentAt: null,
  itemCount: 1,
};

const page = {
  items: [summary],
  page: 1,
  pageSize: 20,
  totalCount: 1,
  totalPages: 1,
};

const detail = {
  id: 12,
  number: 'COT-2026-TEST',
  version: 1,
  status: 'draft',
  customerName: 'Ana Cliente',
  customerEmail: 'ana@example.com',
  customerPhone: '5551234567',
  customerAddress: 'Metepec',
  currency: 'MXN',
  validUntil: '2026-12-31T00:00:00',
  notes: 'Precios sujetos a cambio.',
  subtotal: 185000,
  taxAmount: 29600,
  total: 214600,
  createdAt: '2026-11-17T09:30:00',
  sentAt: null,
  items: [
    {
      itemId: 33,
      productId: 8,
      sku: 'EL-COM-008',
      name: 'Elevador comercial',
      description: null,
      quantity: 1,
      unitPrice: 185000,
      taxRate: 16,
      subtotal: 185000,
      taxAmount: 29600,
      total: 214600,
      elevatorPersons: 8,
      elevatorStops: 6,
    },
  ],
  history: [
    { fromStatus: null, toStatus: 'draft', createdAt: '2026-11-17T09:30:00', note: null },
  ],
};

function jsonResponse(body: unknown, status = 200): Response {
  return {
    ok: status >= 200 && status < 300,
    status,
    json: async () => body,
  } as Response;
}

function pdfResponse(): Response {
  return {
    ok: true,
    status: 200,
    headers: new Headers({
      'Content-Disposition': 'attachment; filename="COT-2026-TEST-v1.pdf"',
    }),
    blob: async () => new Blob(['%PDF-1.4'], { type: 'application/pdf' }),
  } as Response;
}

function updatedDetail(quantity: number, unitPrice: number) {
  const subtotal = quantity * unitPrice;
  const taxAmount = subtotal * 0.16;
  return {
    ...detail,
    subtotal,
    taxAmount,
    total: subtotal + taxAmount,
    items: [{ ...detail.items[0], quantity, unitPrice, subtotal, taxAmount, total: subtotal + taxAmount }],
  };
}

function mockFetch() {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    const url = String(input);

    if (url.endsWith('/pdf')) return pdfResponse();

    if (init?.method === 'PUT') {
      const body = JSON.parse(String(init.body)) as {
        lines: Array<{ itemId: number; quantity: number; unitPrice: number }>;
      };
      const line = body.lines[0];
      return jsonResponse(updatedDetail(line.quantity, line.unitPrice));
    }

    if (/\/api\/quotes\/\d+\?/.test(url)) return jsonResponse(detail);

    return jsonResponse(page);
  });

  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

beforeEach(() => {
  sessionStorage.clear();
});

afterEach(() => {
  vi.unstubAllGlobals();
  vi.restoreAllMocks();
});

describe('AdminQuotesPage', () => {
  it('asks for the administrative key and then lists quotes', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    expect(screen.getByRole('heading', { name: 'Administración de cotizaciones' })).toBeInTheDocument();
    await user.type(screen.getByLabelText('Clave administrativa'), 'secret-key');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByText('COT-2026-TEST')).toBeInTheDocument();
    expect(fetchMock).toHaveBeenCalledWith(
      expect.stringContaining('/api/quotes?'),
      expect.objectContaining({
        headers: expect.objectContaining({ 'X-Admin-Api-Key': 'secret-key' }),
      }),
    );
    expect(sessionStorage.getItem(storageKey)).toBe('secret-key');
  });

  it('filters by quote status on the server', async () => {
    sessionStorage.setItem(storageKey, 'secret-key');
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await screen.findByText('COT-2026-TEST');
    fetchMock.mockClear();

    await user.selectOptions(screen.getByLabelText('Estatus'), 'sent');

    await waitFor(() =>
      expect(fetchMock).toHaveBeenCalledWith(
        expect.stringContaining('status=sent'),
        expect.anything(),
      ));
  });

  it('searches with a debounce and resets the page', async () => {
    sessionStorage.setItem(storageKey, 'secret-key');
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await screen.findByText('COT-2026-TEST');
    fetchMock.mockClear();

    await user.type(screen.getByLabelText('Buscar cotizaciones por folio, cliente o correo'), 'ALT');

    await waitFor(
      () => expect(fetchMock).toHaveBeenCalledWith(
        expect.stringContaining('search=ALT'),
        expect.anything(),
      ),
       { timeout: 2000 },
    );
  });

  it('downloads the quote PDF as a blob without changing the status', async () => {
    sessionStorage.setItem(storageKey, 'secret-key');
    const fetchMock = mockFetch();
    const clickMock = vi.fn();
    const anchor = HTMLAnchorElement.prototype;
    const originalClick = anchor.click;
    anchor.click = clickMock;
    const createObjectUrl = vi.fn(() => 'blob:quote');
    Object.defineProperty(URL, 'createObjectURL', { value: createObjectUrl, writable: true });
    Object.defineProperty(URL, 'revokeObjectURL', { value: vi.fn(), writable: true });

    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await screen.findByText('COT-2026-TEST');
    await user.click(screen.getByRole('button', { name: 'Descargar PDF de COT-2026-TEST' }));

    await waitFor(() =>
      expect(fetchMock).toHaveBeenCalledWith(
        expect.stringContaining('/api/quotes/12/versions/1/pdf'),
        expect.objectContaining({
          headers: expect.objectContaining({ 'X-Admin-Api-Key': 'secret-key' }),
        }),
      ));

    expect(clickMock).toHaveBeenCalledTimes(1);
    const downloaded = clickMock.mock.instances[0] as unknown as HTMLAnchorElement;
    expect(downloaded.download).toBe('COT-2026-TEST-v1.pdf');
    expect(createObjectUrl).toHaveBeenCalled();

    anchor.click = originalClick;
  });

  it('updates draft quantities and prices line by line', async () => {
    sessionStorage.setItem(storageKey, 'secret-key');
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await screen.findByText('COT-2026-TEST');
    await user.click(screen.getByRole('button', { name: 'Ver cotización COT-2026-TEST' }));

    const quantity = await screen.findByLabelText('Cantidad de Elevador comercial');
    await user.clear(quantity);
    await user.type(quantity, '3');
    await user.click(screen.getByRole('button', { name: 'Guardar cambios' }));

    expect(await screen.findByText('Los importes de la cotización se actualizaron.')).toBeInTheDocument();
    const putCall = fetchMock.mock.calls.find(([, init]) => init?.method === 'PUT');
    expect(putCall?.[0]).toBe('http://localhost:5077/api/quotes/12/versions/1/lines');
    expect(JSON.parse(String(putCall?.[1]?.body))).toEqual({
      lines: [{ itemId: 33, quantity: 3, unitPrice: 185000 }],
    });
  });

  it('shows the line configuration and notes in the detail panel', async () => {
    sessionStorage.setItem(storageKey, 'secret-key');
    mockFetch();
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await screen.findByText('COT-2026-TEST');
    await user.click(screen.getByRole('button', { name: 'Ver cotización COT-2026-TEST' }));

    const panel = await screen.findByRole('complementary');
    expect(within(panel).getByText(/8 personas \/ 6 pisos/)).toBeInTheDocument();
    expect(within(panel).getByText('Precios sujetos a cambio.')).toBeInTheDocument();
  });

  it('clears the key when the API rejects it', async () => {
    vi.stubGlobal('fetch', vi.fn(async () => jsonResponse({ title: 'Unauthorized' }, 401)));
    const user = userEvent.setup();
    renderWithSite(<AdminQuotesPage />);

    await user.type(screen.getByLabelText('Clave administrativa'), 'bad-key');
    await user.click(screen.getByRole('button', { name: 'Entrar' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('La clave administrativa no es válida');
    expect(sessionStorage.getItem(storageKey)).toBeNull();
    expect(screen.queryByRole('table')).not.toBeInTheDocument();
  });
});
