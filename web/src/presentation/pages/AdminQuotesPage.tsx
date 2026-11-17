import { useEffect, useRef, useState, type FormEvent } from 'react';
import {
  AdminApiError,
  downloadQuotePdf,
  getQuote,
  listQuotes,
  updateQuoteLines,
  type QuoteDetail,
  type QuoteItem,
  type QuotePage,
  type QuoteStatus,
  type QuoteSummary,
} from '../../infrastructure/adminQuoteApi';
import { AdminLayout } from '../components/admin/AdminLayout';
import './AdminQuotesPage.css';

const storageKey = 'altius.adminApiKey';
const pageSize = 20;

const statusLabels: Record<QuoteStatus, string> = {
  draft: 'Borrador',
  sent: 'Enviada',
  accepted: 'Aceptada',
  rejected: 'Rechazada',
  expired: 'Expirada',
  superseded: 'Reemplazada',
};

interface EditableLine {
  itemId: number;
  name: string;
  configuration: string;
  quantity: string;
  unitPrice: string;
  taxRate: number;
}

function toEditableLines(items: QuoteItem[]): EditableLine[] {
  return items
    .filter((item): item is QuoteItem & { itemId: number } => item.itemId != null)
    .map((item) => ({
      itemId: item.itemId,
      name: item.name,
      configuration: formatConfiguration(item),
      quantity: String(item.quantity),
      unitPrice: String(item.unitPrice),
      taxRate: item.taxRate,
    }));
}

function numeric(value: string): number {
  const parsed = Number(value);
  return Number.isFinite(parsed) ? parsed : 0;
}

function formatMoney(value: number, currency = 'MXN'): string {
  return new Intl.NumberFormat('es-MX', { style: 'currency', currency }).format(value);
}

function formatDate(value: string | null): string {
  if (!value) return '—';
  const date = new Date(value);
  return Number.isNaN(date.getTime())
    ? '—'
    : date.toLocaleDateString('es-MX', { day: '2-digit', month: '2-digit', year: 'numeric' });
}

function formatConfiguration(item: QuoteItem): string {
  if (item.elevatorPersons == null) return '—';
  return item.elevatorStops == null
    ? `${item.elevatorPersons} personas`
    : `${item.elevatorPersons} personas / ${item.elevatorStops} pisos`;
}

export function AdminQuotesPage() {
  const [apiKey, setApiKey] = useState(() => sessionStorage.getItem(storageKey) ?? '');
  const [keyInput, setKeyInput] = useState('');
  const [authError, setAuthError] = useState('');
  const [statusFilter, setStatusFilter] = useState('');
  const [search, setSearch] = useState('');
  const [debouncedSearch, setDebouncedSearch] = useState('');
  const [page, setPage] = useState(1);
  const [pageData, setPageData] = useState<QuotePage | null>(null);
  const [listLoading, setListLoading] = useState(false);
  const [listError, setListError] = useState('');
  const [reloadToken, setReloadToken] = useState(0);
  const [selected, setSelected] = useState<QuoteDetail | null>(null);
  const [detailLoading, setDetailLoading] = useState(false);
  const [detailError, setDetailError] = useState('');
  const [draftLines, setDraftLines] = useState<EditableLine[]>([]);
  const [saving, setSaving] = useState(false);
  const [saveSuccess, setSaveSuccess] = useState('');
  const [saveError, setSaveError] = useState('');
  const [pdfQuoteId, setPdfQuoteId] = useState<number | null>(null);
  const [pdfError, setPdfError] = useState('');
  const detailRef = useRef<HTMLElement>(null);

  useEffect(() => {
    const timer = window.setTimeout(() => {
      setDebouncedSearch(search.trim());
      setPage(1);
    }, 350);
    return () => window.clearTimeout(timer);
  }, [search]);

  useEffect(() => {
    if (!apiKey) return;

    const controller = new AbortController();
    setListLoading(true);
    setListError('');

    listQuotes({
      apiKey,
      status: statusFilter || undefined,
      search: debouncedSearch || undefined,
      page,
      pageSize,
      signal: controller.signal,
    })
      .then((data) => {
        if (!controller.signal.aborted) setPageData(data);
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) handleApiError(error, 'No fue posible cargar las cotizaciones.', setListError);
      })
      .finally(() => {
        if (!controller.signal.aborted) setListLoading(false);
      });

    return () => controller.abort();
    // eslint-disable-next-line react-hooks/exhaustive-deps
  }, [apiKey, statusFilter, debouncedSearch, page, reloadToken]);

  useEffect(() => {
    if (selected) detailRef.current?.focus();
  }, [selected]);

  function handleApiError(
    error: unknown,
    fallback: string,
    setter: (message: string) => void,
  ) {
    if (error instanceof AdminApiError) {
      if (error.status === 401) {
        signOut('La clave administrativa no es válida. Vuelve a capturarla.');
        return;
      }
      setter(error.message);
      return;
    }
    setter(error instanceof Error ? error.message : fallback);
  }

  function signOut(message = '') {
    sessionStorage.removeItem(storageKey);
    setApiKey('');
    setKeyInput('');
    setAuthError(message);
    setPageData(null);
    setSelected(null);
    setListError('');
    setDetailError('');
  }

  function submitKey(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    const value = keyInput.trim();
    if (!value) {
      setAuthError('Escribe la clave administrativa.');
      return;
    }

    sessionStorage.setItem(storageKey, value);
    setAuthError('');
    setListError('');
    setApiKey(value);
  }

  function refreshList() {
    setReloadToken((token) => token + 1);
  }

  async function openDetail(summary: QuoteSummary) {
    setDetailLoading(true);
    setDetailError('');
    setSaveError('');
    setSaveSuccess('');
    setPdfError('');
    try {
      const detail = await getQuote(summary.id, summary.version, apiKey);
      setSelected(detail);
      setDraftLines(toEditableLines(detail.items));
    } catch (error) {
      handleApiError(error, 'No fue posible cargar el detalle de la cotización.', setDetailError);
    } finally {
      setDetailLoading(false);
    }
  }

  function updateLine(itemId: number, field: 'quantity' | 'unitPrice', value: string) {
    setSaveSuccess('');
    setSaveError('');
    setDraftLines((lines) =>
      lines.map((line) => (line.itemId === itemId ? { ...line, [field]: value } : line)));
  }

  const hasInvalidLines = draftLines.some(
    (line) =>
      line.quantity.trim() === '' ||
      line.unitPrice.trim() === '' ||
      numeric(line.quantity) <= 0 ||
      numeric(line.unitPrice) < 0,
  );

  function previewTotals() {
    const source = draftLines.length > 0
      ? draftLines.map((line) => {
        const subtotal = numeric(line.quantity) * numeric(line.unitPrice);
        const taxAmount = subtotal * line.taxRate / 100;
        return { subtotal, taxAmount, total: subtotal + taxAmount };
      })
      : (selected?.items ?? []).map((item) => ({
        subtotal: item.subtotal,
        taxAmount: item.taxAmount,
        total: item.total,
      }));

    return source.reduce(
      (totals, line) => ({
        subtotal: totals.subtotal + line.subtotal,
        taxAmount: totals.taxAmount + line.taxAmount,
        total: totals.total + line.total,
      }),
      { subtotal: 0, taxAmount: 0, total: 0 },
    );
  }

  async function saveLines() {
    if (!selected) return;

    if (hasInvalidLines) {
      setSaveError('Indica una cantidad mayor que cero y un precio unitario mayor o igual a cero.');
      return;
    }

    setSaving(true);
    setSaveError('');
    setSaveSuccess('');
    try {
      const updated = await updateQuoteLines(
        selected.id,
        selected.version,
        draftLines.map((line) => ({
          itemId: line.itemId,
          quantity: numeric(line.quantity),
          unitPrice: numeric(line.unitPrice),
        })),
        apiKey,
      );
      setSelected(updated);
      setDraftLines(toEditableLines(updated.items));
      setSaveSuccess('Los importes de la cotización se actualizaron.');
      refreshList();
    } catch (error) {
      handleApiError(error, 'No fue posible guardar los cambios.', setSaveError);
    } finally {
      setSaving(false);
    }
  }

  async function downloadPdf(id: number, version: number) {
    setPdfQuoteId(id);
    setPdfError('');
    try {
      const { blob, fileName } = await downloadQuotePdf(id, version, apiKey);
      const url = URL.createObjectURL(blob);
      const anchor = document.createElement('a');
      anchor.href = url;
      anchor.download = fileName;
      document.body.appendChild(anchor);
      anchor.click();
      anchor.remove();
      URL.revokeObjectURL(url);
    } catch (error) {
      handleApiError(error, 'No fue posible generar el PDF de la cotización.', setPdfError);
    } finally {
      setPdfQuoteId(null);
    }
  }

  const totals = previewTotals();

  return (
    <AdminLayout signedIn={Boolean(apiKey)} onSignOut={() => signOut()}>
      {!apiKey ? (
        <section className="admin-access" aria-labelledby="admin-access-title">
          <div className="admin-access-icon" aria-hidden="true">
            <i className="fas fa-lock" />
          </div>
          <h1 id="admin-access-title">Administración de cotizaciones</h1>
          <p>Captura la clave administrativa para consultar y actualizar las cotizaciones.</p>
          <form className="admin-access-form" onSubmit={submitKey}>
            <label>
              Clave administrativa
              <input
                type="password"
                name="adminApiKey"
                autoComplete="current-password"
                value={keyInput}
                onChange={(event) => setKeyInput(event.target.value)}
                aria-describedby={authError ? 'admin-access-error' : undefined}
              />
            </label>
            {authError && (
              <p id="admin-access-error" className="admin-banner error" role="alert">{authError}</p>
            )}
            <button className="admin-button primary" type="submit">
              <i className="fas fa-arrow-right-to-bracket" aria-hidden="true" />
              Entrar
            </button>
          </form>
          <p className="admin-access-note">
            La clave se guarda solo en esta pestaña. Se sustituirá por usuarios y roles en una tarea posterior.
          </p>
        </section>
      ) : (
        <>
          <header className="admin-page-head">
            <div>
              <p className="admin-eyebrow">Panel interno</p>
              <h1>Cotizaciones</h1>
              <p>Consulta las solicitudes, ajusta importes en borrador y descarga el PDF para el cliente.</p>
            </div>
            <button className="admin-button ghost" type="button" onClick={refreshList}>
              <i className="fas fa-rotate-right" aria-hidden="true" />
              Actualizar
            </button>
          </header>

          <section className="admin-filters" aria-label="Filtros de cotizaciones">
            <label>
              Estatus
              <select
                id="admin-status-filter"
                name="status"
                value={statusFilter}
                onChange={(event) => {
                  setStatusFilter(event.target.value);
                  setPage(1);
                }}
              >
                <option value="">Todas</option>
                {Object.entries(statusLabels).map(([value, label]) => (
                  <option key={value} value={value}>{label}</option>
                ))}
              </select>
            </label>
            <label>
              Buscar
              <span className="admin-search">
                <i className="fas fa-search" aria-hidden="true" />
                <input
                  id="admin-quote-search"
                  name="quoteSearch"
                  type="search"
                  value={search}
                  onChange={(event) => setSearch(event.target.value)}
                  placeholder="Folio, cliente o correo"
                  aria-label="Buscar cotizaciones por folio, cliente o correo"
                />
              </span>
            </label>
          </section>

          {listError && (
            <div className="admin-banner error" role="alert">
              <span>{listError}</span>
              <button className="admin-button ghost" type="button" onClick={refreshList}>Reintentar</button>
            </div>
          )}
          {pdfError && <div className="admin-banner error" role="alert">{pdfError}</div>}

          <div className={`admin-workspace${selected ? ' with-detail' : ''}`}>
            <section className="admin-list-card" aria-labelledby="admin-list-title">
              <div className="admin-list-head">
                <h2 id="admin-list-title">Cotizaciones</h2>
                {pageData && <span>{pageData.totalCount} en total</span>}
              </div>

              {listLoading && <p className="admin-message" role="status">Cargando cotizaciones...</p>}
              {!listLoading && pageData && pageData.items.length === 0 && (
                <p className="admin-message">No hay cotizaciones con estos filtros.</p>
              )}

              {!listLoading && pageData && pageData.items.length > 0 && (
                <div className="admin-table-wrap">
                  <table className="admin-table">
                    <caption className="visually-hidden">Cotizaciones registradas</caption>
                    <thead>
                      <tr>
                        <th scope="col">Folio</th>
                        <th scope="col">Cliente</th>
                        <th scope="col">Estatus</th>
                        <th scope="col">Total</th>
                        <th scope="col">Fecha</th>
                        <th scope="col"><span className="visually-hidden">Acciones</span></th>
                      </tr>
                    </thead>
                    <tbody>
                      {pageData.items.map((quote) => (
                        <tr key={quote.id}>
                          <td data-label="Folio">
                            <strong>{quote.number}</strong>
                            <span className="admin-version">v{quote.version} · {quote.itemCount} partidas</span>
                          </td>
                          <td data-label="Cliente">
                            {quote.customerName}
                            {quote.customerEmail && <span className="admin-version">{quote.customerEmail}</span>}
                          </td>
                          <td data-label="Estatus">
                            <span className={`admin-status status-${quote.status}`}>{statusLabels[quote.status]}</span>
                          </td>
                          <td data-label="Total">{formatMoney(quote.total, quote.currency)}</td>
                          <td data-label="Fecha">{formatDate(quote.createdAt)}</td>
                          <td className="admin-row-actions">
                            <button
                              className="admin-button ghost"
                              type="button"
                              onClick={() => void openDetail(quote)}
                              aria-label={`Ver cotización ${quote.number}`}
                            >
                              <i className="fas fa-eye" aria-hidden="true" />
                              Ver
                            </button>
                            <button
                              className="admin-button ghost"
                              type="button"
                              onClick={() => void downloadPdf(quote.id, quote.version)}
                              disabled={pdfQuoteId === quote.id}
                              aria-label={`Descargar PDF de ${quote.number}`}
                            >
                              <i className={`fas ${pdfQuoteId === quote.id ? 'fa-spinner fa-spin' : 'fa-file-pdf'}`} aria-hidden="true" />
                              {pdfQuoteId === quote.id ? 'Generando...' : 'PDF'}
                            </button>
                          </td>
                        </tr>
                      ))}
                    </tbody>
                  </table>
                </div>
              )}

              {pageData && pageData.totalPages > 0 && (
                <nav className="admin-pagination" aria-label="Paginación de cotizaciones">
                  <button
                    className="admin-button ghost"
                    type="button"
                    onClick={() => setPage((current) => Math.max(1, current - 1))}
                    disabled={pageData.page <= 1}
                  >
                    Anterior
                  </button>
                  <span>Página {pageData.page} de {pageData.totalPages}</span>
                  <button
                    className="admin-button ghost"
                    type="button"
                    onClick={() => setPage((current) => Math.min(pageData.totalPages, current + 1))}
                    disabled={pageData.page >= pageData.totalPages}
                  >
                    Siguiente
                  </button>
                </nav>
              )}
            </section>

            <aside
              className="admin-detail"
              aria-labelledby="admin-detail-title"
              tabIndex={-1}
              ref={detailRef}
            >
              {detailLoading && <p className="admin-message" role="status">Cargando detalle...</p>}
              {!detailLoading && detailError && (
                <div className="admin-banner error" role="alert">{detailError}</div>
              )}
              {!detailLoading && !selected && !detailError && (
                <div className="admin-detail-empty">
                  <i className="fas fa-file-invoice" aria-hidden="true" />
                  <h2 id="admin-detail-title">Detalle de la cotización</h2>
                  <p>Selecciona una cotización del listado para ver sus partidas y descargar el PDF.</p>
                </div>
              )}

              {!detailLoading && selected && (
                <>
                  <div className="admin-detail-head">
                    <div>
                      <p className="admin-eyebrow">Cotización</p>
                      <h2 id="admin-detail-title">{selected.number}</h2>
                      <p className="admin-version">Versión {selected.version} · Creada {formatDate(selected.createdAt)}</p>
                    </div>
                    <span className={`admin-status status-${selected.status}`}>{statusLabels[selected.status]}</span>
                  </div>

                  <div className="admin-detail-actions">
                    <button
                      className="admin-button primary"
                      type="button"
                      onClick={() => void downloadPdf(selected.id, selected.version)}
                      disabled={pdfQuoteId === selected.id}
                    >
                      <i className={`fas ${pdfQuoteId === selected.id ? 'fa-spinner fa-spin' : 'fa-file-pdf'}`} aria-hidden="true" />
                      {pdfQuoteId === selected.id ? 'Generando PDF...' : 'Descargar PDF'}
                    </button>
                  </div>

                  <dl className="admin-customer">
                    <div><dt>Cliente</dt><dd>{selected.customerName}</dd></div>
                    <div><dt>Correo</dt><dd>{selected.customerEmail ?? 'No especificado'}</dd></div>
                    <div><dt>Teléfono</dt><dd>{selected.customerPhone ?? 'No especificado'}</dd></div>
                    <div><dt>Vigencia</dt><dd>{formatDate(selected.validUntil)}</dd></div>
                  </dl>

                  {selected.status === 'draft' ? (
                    <section className="admin-lines" aria-labelledby="admin-lines-title">
                      <h3 id="admin-lines-title">Partidas e importes</h3>
                      <p className="admin-hint">Edita la cantidad y el precio unitario; los totales se recalculan automáticamente.</p>
                      <ul className="admin-line-list">
                        {draftLines.map((line) => (
                          <li key={line.itemId}>
                            <div className="admin-line-name">
                              <strong>{line.name}</strong>
                              <span>{line.configuration} · IVA {line.taxRate}%</span>
                            </div>
                            <div className="admin-line-inputs">
                              <label>
                                Cantidad
                                <input
                                  id={`admin-line-${line.itemId}-quantity`}
                                  name={`line-quantity-${line.itemId}`}
                                  type="number"
                                  min="0"
                                  step="any"
                                  value={line.quantity}
                                  onChange={(event) => updateLine(line.itemId, 'quantity', event.target.value)}
                                  aria-label={`Cantidad de ${line.name}`}
                                />
                              </label>
                              <label>
                                Precio unitario
                                <input
                                  id={`admin-line-${line.itemId}-price`}
                                  name={`line-price-${line.itemId}`}
                                  type="number"
                                  min="0"
                                  step="0.01"
                                  value={line.unitPrice}
                                  onChange={(event) => updateLine(line.itemId, 'unitPrice', event.target.value)}
                                  aria-label={`Precio unitario de ${line.name}`}
                                />
                              </label>
                              <span className="admin-line-total">
                                {formatMoney(
                                  numeric(line.quantity) * numeric(line.unitPrice) * (1 + line.taxRate / 100),
                                  selected.currency,
                                )}
                              </span>
                            </div>
                          </li>
                        ))}
                      </ul>

                      {saveError && <p className="admin-banner error" role="alert">{saveError}</p>}
                      {saveSuccess && <p className="admin-banner success" role="status">{saveSuccess}</p>}

                      <button
                        className="admin-button primary"
                        type="button"
                        onClick={() => void saveLines()}
                        disabled={saving || hasInvalidLines}
                      >
                        <i className={`fas ${saving ? 'fa-spinner fa-spin' : 'fa-floppy-disk'}`} aria-hidden="true" />
                        {saving ? 'Guardando...' : 'Guardar cambios'}
                      </button>
                    </section>
                  ) : (
                    <section className="admin-lines" aria-labelledby="admin-lines-title">
                      <h3 id="admin-lines-title">Partidas</h3>
                      <p className="admin-hint">Solo las cotizaciones en borrador se pueden editar.</p>
                      <ul className="admin-line-list">
                        {selected.items.map((item) => (
                          <li key={`${item.itemId ?? item.name}-${item.name}`}>
                            <div className="admin-line-name">
                              <strong>{item.name}</strong>
                              <span>{formatConfiguration(item)}</span>
                            </div>
                            <div className="admin-line-readonly">
                              <span>{item.quantity} × {formatMoney(item.unitPrice, selected.currency)}</span>
                              <strong>{formatMoney(item.total, selected.currency)}</strong>
                            </div>
                          </li>
                        ))}
                      </ul>
                    </section>
                  )}

                  <dl className="admin-totals">
                    <div><dt>Subtotal</dt><dd>{formatMoney(totals.subtotal, selected.currency)}</dd></div>
                    <div><dt>IVA</dt><dd>{formatMoney(totals.taxAmount, selected.currency)}</dd></div>
                    <div className="admin-total-row"><dt>Total</dt><dd>{formatMoney(totals.total, selected.currency)}</dd></div>
                  </dl>

                  {selected.notes && (
                    <section className="admin-notes">
                      <h3>Notas</h3>
                      <p>{selected.notes}</p>
                    </section>
                  )}

                  <section className="admin-history" aria-labelledby="admin-history-title">
                    <h3 id="admin-history-title">Historial</h3>
                    <ul>
                      {selected.history.map((entry, index) => (
                        <li key={`${entry.createdAt}-${index}`}>
                          <span>{formatDate(entry.createdAt)}</span>
                          {entry.fromStatus ? `${statusLabels[entry.fromStatus as QuoteStatus] ?? entry.fromStatus} → ` : 'Inicio → '}
                          {statusLabels[entry.toStatus as QuoteStatus] ?? entry.toStatus}
                          {entry.note && <em>{entry.note}</em>}
                        </li>
                      ))}
                    </ul>
                  </section>
                </>
              )}
            </aside>
          </div>
        </>
      )}
    </AdminLayout>
  );
}
