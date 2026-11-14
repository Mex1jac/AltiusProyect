import { screen, waitFor, within } from '@testing-library/react';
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
    elevatorModelId: null,
  },
  {
    id: 8,
    categoryId: 3,
    sku: 'TEST-20261105-86B16D-P02',
    name: 'Elevador comercial TEST',
    description: 'Elevador configurable.',
    unit: 'pieza',
    unitPrice: 185000,
    currency: 'MXN',
    isActive: true,
    elevatorModelId: 1,
  },
];

const elevatorOptions = { persons: [4, 6, 8, 10], minFloors: 2, maxFloors: 15 };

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

    if (String(input).endsWith('/api/catalog/elevator-models/1/options')) {
      return { ok: true, status: 200, json: async () => elevatorOptions } as Response;
    }

    return { ok: true, status: 200, json: async () => [] } as Response;
  });
  vi.stubGlobal('fetch', fetchMock);
  return fetchMock;
}

async function cardForAsync(name: string): Promise<HTMLElement> {
  const card = (await screen.findByText(name)).closest('article');
  if (!card) throw new Error(`Card for ${name} was not found.`);
  return card;
}

function expectNoPricesOrMeasurements() {
  const text = document.body.textContent ?? '';
  expect(text).not.toMatch(/125[.,]000|185[.,]000|\$/);
  expect(text).not.toMatch(/\bkg\b/i);
  expect(text).not.toMatch(/\d+\s*mm/i);
  expect(text).not.toMatch(/foso|huida/i);
  expect(text).not.toMatch(/\d+\s*(mts|metros)\b/i);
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

  it('submits selected product IDs, quantities and contact without prices or measurements', async () => {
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
    expectNoPricesOrMeasurements();
  });

  it('asks for persons and floors only on configurable products', async () => {
    mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));

    expect(await screen.findByLabelText('Personas de Elevador comercial TEST')).toBeInTheDocument();
    expect(screen.getByLabelText('Pisos de Elevador comercial TEST')).toBeInTheDocument();
    expect(screen.queryByLabelText('Personas de Elevador panorámico')).not.toBeInTheDocument();
    expectNoPricesOrMeasurements();
  });

  it('blocks submission when a configurable product has no persons or floors', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));
    await screen.findByLabelText('Personas de Elevador comercial TEST');
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Selecciona el número de personas y de pisos');
    expect(fetchMock).not.toHaveBeenCalledWith(
      'http://localhost:5077/api/quotes/requests',
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('sends persons and floors for configurable products and summarizes them', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));
    await user.selectOptions(await screen.findByLabelText('Personas de Elevador comercial TEST'), '8');
    await user.selectOptions(screen.getByLabelText('Pisos de Elevador comercial TEST'), '6');

    expect(screen.getByText('1 × Elevador comercial TEST — 8 personas, 6 pisos')).toBeInTheDocument();
    expectNoPricesOrMeasurements();

    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('status')).toHaveTextContent('COT-2026-TEST');
    const request = fetchMock.mock.calls.find(([, options]) => options?.method === 'POST')?.[1];
    expect(JSON.parse(String(request?.body))).toEqual({
      customerName: 'Ana Cliente',
      email: 'ana@example.com',
      phone: null,
      lines: [{ productId: 8, quantity: 1, persons: 8, floors: 6 }],
    });
  });

  it('requires a contact method before submitting', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador panorámico')).getByRole('button', { name: 'Agregar' }));
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('alert')).toHaveTextContent('Indica un correo o teléfono');
    expect(fetchMock).not.toHaveBeenCalledWith(
      'http://localhost:5077/api/quotes/requests',
      expect.objectContaining({ method: 'POST' }),
    );
  });

  it('starts a new quote after a request is submitted and clears selection', async () => {
    mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));
    await user.selectOptions(await screen.findByLabelText('Personas de Elevador comercial TEST'), '8');
    await user.selectOptions(screen.getByLabelText('Pisos de Elevador comercial TEST'), '6');
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('status')).toHaveTextContent('COT-2026-TEST');
    await user.click(screen.getByRole('button', { name: 'Nueva cotización' }));

    expect(screen.queryByRole('status')).not.toBeInTheDocument();
    expect(screen.getByRole('button', { name: 'Enviar solicitud' })).toBeDisabled();
    expect(screen.getByLabelText(/Nombre/)).toHaveValue('');
    expect(screen.getByLabelText('Correo electrónico')).toHaveValue('');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));
    expect(await screen.findByLabelText('Personas de Elevador comercial TEST')).toHaveValue('');
    expect(screen.getByLabelText('Pisos de Elevador comercial TEST')).toHaveValue('');
  });

  it('clears the submitted selection so a new request does not resend previous products', async () => {
    const fetchMock = mockFetch();
    const user = userEvent.setup();
    renderApp('/cotizaciones/');

    await user.click(within(await cardForAsync('Elevador comercial TEST')).getByRole('button', { name: 'Agregar' }));
    await user.selectOptions(await screen.findByLabelText('Personas de Elevador comercial TEST'), '8');
    await user.selectOptions(screen.getByLabelText('Pisos de Elevador comercial TEST'), '6');
    await user.type(screen.getByLabelText(/Nombre/), 'Ana Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'ana@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    expect(await screen.findByRole('status')).toHaveTextContent('COT-2026-TEST');
    expect(screen.queryByText(/Elevador comercial TEST — 8 personas/)).not.toBeInTheDocument();
    expect(screen.getByText('Agrega productos del catálogo para comenzar.')).toBeInTheDocument();
    expect(screen.getByLabelText(/Nombre/)).toHaveValue('');
    expect(screen.getByLabelText('Correo electrónico')).toHaveValue('');

    await user.click(within(await cardForAsync('Elevador panorámico')).getByRole('button', { name: 'Agregar' }));
    await user.type(screen.getByLabelText(/Nombre/), 'Luis Cliente');
    await user.type(screen.getByLabelText('Correo electrónico'), 'luis@example.com');
    await user.click(screen.getByRole('button', { name: 'Enviar solicitud' }));

    await waitFor(() => {
      const posts = fetchMock.mock.calls.filter(([, options]) => options?.method === 'POST');
      expect(posts).toHaveLength(2);
    });
    const posts = fetchMock.mock.calls.filter(([, options]) => options?.method === 'POST');
    const secondBody = JSON.parse(String(posts[1]?.[1]?.body));
    expect(secondBody).toEqual({
      customerName: 'Luis Cliente',
      email: 'luis@example.com',
      phone: null,
      lines: [{ productId: 7, quantity: 1 }],
    });
  });
});
