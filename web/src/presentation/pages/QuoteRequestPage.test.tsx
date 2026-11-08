import { screen, waitFor } from '@testing-library/react';
import userEvent from '@testing-library/user-event';
import { afterEach, describe, expect, it, vi } from 'vitest';
import { renderApp } from '../../test/renderHelper';

const products = [
  {
    id: 7,
    categoryId: 2,
    sku: 'EL-007',
    name: 'Elevador panorámico',
    description: 'Elevador para espacios comerciales.',
    unit: 'pieza',
    unitPrice: 125000,
    currency: 'MXN',
    isActive: true,
  },
];

function mockFetch() {
  const fetchMock = vi.fn(async (input: RequestInfo | URL, init?: RequestInit) => {
    if (init?.method === 'POST') {
      return {
        ok: true,
        status: 201,
        json: async () => ({ quoteNumber: 'COT-2026-TEST' }),
      } as Response;
    }

    if (String(input).endsWith('/api/catalog/products')) {
      return { ok: true, status: 200, json: async () => products } as Response;
    }

    return { ok: true, status: 200, json: async () => [] } as Response;
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

afterEach(() => vi.unstubAllGlobals());

describe('QuoteRequestPage', () => {
  it('is reachable from the main navigation and loads catalog products', async () => {
    mockFetch();
    const user = userEvent.setup();
    renderApp('/');

    await user.click(screen.getByRole('link', { name: 'Cotizaciones' }));

    expect(await screen.findByRole('heading', { name: 'Solicitud de cotización' })).toBeInTheDocument();
    expect(await screen.findByText('Elevador panorámico')).toBeInTheDocument();
    expect(document.title).toBe('Cotizaciones - Elevadores Altius');
  });

  it('submits selected product IDs, quantities and contact without client-supplied prices', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click((await screen.findAllByRole('button', { name: 'Agregar' }))[0]);
    await user.clear(screen.getByLabelText('Cantidad de Elevador panorámico'));
    await user.type(screen.getByLabelText('Cantidad de Elevador panorámico'), '2');
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('status')).toHaveTextContent('COT-2026-TEST');
    await waitFor(() => expect(fetchMock).toHaveBeenCalledWith(
      'http://localhost:5077/api/quotes/requests',
      expect.objectContaining({ method: 'POST' }),
    ));
    const request = fetchMock.mock.calls.find(([, options]) => options?.method === 'POST')?.[1];
    expect(JSON.parse(String(request?.body))).toEqual({
      customerName: 'Ana Cliente',
      email: 'ana@example.com',
      phone: null,
      lines: [{ productId: 7, quantity: 2 }],
    });
  });

  it('requires a contact method before submitting', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(await screen.findByRole('button', { name: /agregar/i }));
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Indica un correo o teléfono');
    expect(fetchMock).not.toHaveBeenCalledWith(
      'http://localhost:5077/api/quotes/requests',
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('starts a new quote after a request is submitted', async () => {
    mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click((await screen.findAllByRole('button', { name: 'Agregar' }))[0]);
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('status')).toHaveTextContent('COT-2026-TEST');
    await user.click(screen.getByRole('button', { name: 'Nueva cotización' }));

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar solicitud' })).toBeDisabled();
    expect(screen.getAllByRole('button', { name: 'Agregar' })).toHaveLength(1);
    expect(screen.getByLabelText(/Nombre/)).toHaveValue('');
    expect(screen.getByLabelText('Correo electrónico')).toHaveValue('');
  });
});