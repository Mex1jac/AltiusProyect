import { useEffect, useState, type FormEvent } from 'react';
import { useSite } from '../siteContext';
import {
  getCatalogProducts,
  getElevatorOptions,
  submitPublicQuoteRequest,
  type CatalogProduct,
  type ElevatorOptions,
} from '../../infrastructure/quoteRequestApi';
import './QuoteRequestPage.css';

type ElevatorSelection = { persons: string; floors: string };

function isConfigurable(product: CatalogProduct): boolean {
  return product.elevatorModelId != null;
}

function floorNumbers(options: ElevatorOptions): number[] {
  return Array.from(
    { length: options.maxFloors - options.minFloors + 1 },
    (_, index) => options.minFloors + index,
  );
}

export function QuoteRequestPage() {
  const heroImage = useSite().contact().hero.image;
  const [products, setProducts] = useState<CatalogProduct[]>([]);
  const [selectedProducts, setSelectedProducts] = useState<Record<number, string>>({});
  const [elevatorOptions, setElevatorOptions] = useState<Record<number, ElevatorOptions>>({});
  const [elevatorSelections, setElevatorSelections] = useState<Record<number, ElevatorSelection>>({});
  const [elevatorOptionsError, setElevatorOptionsError] = useState('');
  const [search, setSearch] = useState('');
  const [customerName, setCustomerName] = useState('');
  const [email, setEmail] = useState('');
  const [phone, setPhone] = useState('');
  const [loading, setLoading] = useState(true);
  const [loadError, setLoadError] = useState('');
  const [retryCount, setRetryCount] = useState(0);
  const [formError, setFormError] = useState('');
  const [submitting, setSubmitting] = useState(false);
  const [quoteNumber, setQuoteNumber] = useState('');

  useEffect(() => {
    const controller = new AbortController();

    getCatalogProducts(controller.signal)
      .then((items) => {
        if (!controller.signal.aborted) setProducts(items);
      })
      .catch((error: unknown) => {
        if (!controller.signal.aborted) {
          setLoadError(error instanceof Error ? error.message : 'No fue posible cargar el catálogo.');
        }
      })
      .finally(() => {
        if (!controller.signal.aborted) setLoading(false);
      });

    return () => controller.abort();
  }, [retryCount]);

  function retryCatalog() {
    setLoadError('');
    setLoading(true);
    setRetryCount((count) => count + 1);
  }

  async function loadElevatorOptions(modelId: number) {
    try {
      const options = await getElevatorOptions(modelId);
      setElevatorOptions((current) => ({ ...current, [modelId]: options }));
      setElevatorOptionsError('');
    } catch (error) {
      setElevatorOptionsError(
        error instanceof Error ? error.message : 'No fue posible cargar la configuración del elevador.',
      );
    }
  }

  const filteredProducts = products.filter((product) =>
    `${product.name} ${product.sku} ${product.description ?? ''}`
      .toLocaleLowerCase('es-MX')
      .includes(search.trim().toLocaleLowerCase('es-MX')),
  );
  const selectedItems = products.filter((product) => product.id in selectedProducts);

  function addProduct(product: CatalogProduct) {
    setSelectedProducts((current) => ({ ...current, [product.id]: current[product.id] ?? '1' }));
    if (isConfigurable(product)) {
      setElevatorSelections((current) => ({
        ...current,
        [product.id]: current[product.id] ?? { persons: '', floors: '' },
      }));
      if (!elevatorOptions[product.elevatorModelId as number]) {
        void loadElevatorOptions(product.elevatorModelId as number);
      }
    }
    setFormError('');
    setQuoteNumber('');
  }

  function removeProduct(productId: number) {
    setSelectedProducts((current) => {
      const next = { ...current };
      delete next[productId];
      return next;
    });
    setElevatorSelections((current) => {
      const next = { ...current };
      delete next[productId];
      return next;
    });
    setQuoteNumber('');
  }

  function updateQuantity(productId: number, value: string) {
    setSelectedProducts((current) => ({ ...current, [productId]: value }));
    setQuoteNumber('');
  }

  function updateElevatorSelection(productId: number, field: keyof ElevatorSelection, value: string) {
    setElevatorSelections((current) => ({
      ...current,
      [productId]: { ...(current[productId] ?? { persons: '', floors: '' }), [field]: value },
    }));
    setQuoteNumber('');
  }

  function elevatorSummary(product: CatalogProduct): string {
    const selection = elevatorSelections[product.id];
    if (!isConfigurable(product) || !selection?.persons || !selection?.floors) {
      return '';
    }
    return ` — ${selection.persons} personas, ${selection.floors} pisos`;
  }

  function resetQuoteForm() {
    setSelectedProducts({});
    setElevatorSelections({});
    setFormError('');
    setCustomerName('');
    setEmail('');
    setPhone('');
  }

  function startNewQuote() {
    resetQuoteForm();
    setQuoteNumber('');
  }

  async function submitRequest(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setFormError('');

    if (selectedItems.length === 0) {
      setFormError('Selecciona al menos un producto para continuar.');
      return;
    }

    if (selectedItems.some((product) => !Number.isFinite(Number(selectedProducts[product.id])) || Number(selectedProducts[product.id]) <= 0)) {
      setFormError('Indica una cantidad mayor que cero para cada producto.');
      return;
    }

    if (selectedItems.some((product) => {
      if (!isConfigurable(product)) return false;
      const selection = elevatorSelections[product.id];
      return !selection?.persons || !selection?.floors;
    })) {
      setFormError('Selecciona el número de personas y de pisos para cada elevador.');
      return;
    }

    if (!email.trim() && !phone.trim()) {
      setFormError('Indica un correo o teléfono para que podamos contactarte.');
      return;
    }

    setSubmitting(true);
    try {
      const result = await submitPublicQuoteRequest({
        customerName: customerName.trim(),
        email: email.trim() || null,
        phone: phone.trim() || null,
        lines: selectedItems.map((product) => {
          const quantity = Number(selectedProducts[product.id]);
          if (!isConfigurable(product)) {
            return { productId: product.id, quantity };
          }

          const selection = elevatorSelections[product.id];
          return {
            productId: product.id,
            quantity,
            persons: Number(selection?.persons ?? 0),
            floors: Number(selection?.floors ?? 0),
          };
        }),
      });
      resetQuoteForm();
      setQuoteNumber(result.quoteNumber);
    } catch (error) {
      setFormError(error instanceof Error ? error.message : 'No fue posible enviar la solicitud.');
    } finally {
      setSubmitting(false);
    }
  }

  return (
    <div className="page page-quote-request">
      <section className="quote-hero">
        <img className="quote-hero-bg" src={heroImage} alt="" />
        <div className="quote-hero-overlay" />
        <div className="container quote-hero-content">
          <p className="eyebrow light">Elevadores Altius</p>
          <h1>Solicitud de cotización</h1>
          <p>Selecciona los productos que te interesan y nuestro equipo dará seguimiento a tu solicitud.</p>
        </div>
      </section>

      <section className="quote-request-section section">
        <div className="container">
          <header className="quote-request-heading">
            <p className="eyebrow">Cotizaciones</p>
            <h2>Arma tu solicitud</h2>
            <p>Elige tus productos y completa los datos; el equipo Altius confirmará el alcance y la cotización final.</p>
          </header>

          <div className="quote-request-layout">
            <section className="quote-catalog" aria-labelledby="quote-catalog-title">
              <div className="quote-catalog-header">
                <div>
                  <h3 id="quote-catalog-title">Catálogo de productos</h3>
                  <p>{products.length} productos disponibles</p>
                </div>
                <label className="quote-search">
                  <span className="visually-hidden">Buscar productos</span>
                  <i className="fas fa-search" aria-hidden="true" />
                  <input
                    id="quote-product-search"
                    name="productSearch"
                    type="search"
                    value={search}
                    onChange={(event) => setSearch(event.target.value)}
                    placeholder="Buscar por nombre o SKU"
                    aria-label="Buscar productos"
                  />
                </label>
              </div>

              {loading && <p className="quote-message" role="status">Cargando productos...</p>}
              {!loading && loadError && (
                <div className="quote-message quote-message-error" role="alert">
                  <p>{loadError}</p>
                  <button className="btn btn-outline" type="button" onClick={retryCatalog}>
                    <i className="fas fa-rotate-right" aria-hidden="true" />
                    Reintentar
                  </button>
                </div>
              )}
              {!loading && !loadError && products.length === 0 && (
                <p className="quote-message">No hay productos disponibles por el momento.</p>
              )}
              {!loading && !loadError && products.length > 0 && filteredProducts.length === 0 && (
                <p className="quote-message">No encontramos productos con esa búsqueda.</p>
              )}

              <div className="quote-product-list">
                {filteredProducts.map((product) => {
                  const quantity = selectedProducts[product.id];
                  const isSelected = product.id in selectedProducts;
                  const options = isConfigurable(product)
                    ? elevatorOptions[product.elevatorModelId as number]
                    : undefined;
                  const selection = elevatorSelections[product.id];
                  return (
                    <article className="quote-product" key={product.id}>
                      <div className="quote-product-mark" aria-hidden="true">
                        <i className="fas fa-elevator" />
                      </div>
                      <div className="quote-product-info">
                        <p className="quote-product-sku">{product.sku}</p>
                        <h4>{product.name}</h4>
                        {product.description && <p>{product.description}</p>}
                        {isSelected && isConfigurable(product) && (
                          <div className="quote-elevator-config">
                            {options ? (
                              <>
                                <label className="quote-elevator-field">
                                  <span>Personas</span>
                                  <select
                                    aria-label={`Personas de ${product.name}`}
                                    value={selection?.persons ?? ''}
                                    onChange={(event) => updateElevatorSelection(product.id, 'persons', event.target.value)}
                                  >
                                    <option value="">Selecciona</option>
                                    {options.persons.map((persons) => (
                                      <option key={persons} value={persons}>{persons} personas</option>
                                    ))}
                                  </select>
                                </label>
                                <label className="quote-elevator-field">
                                  <span>Pisos</span>
                                  <select
                                    aria-label={`Pisos de ${product.name}`}
                                    value={selection?.floors ?? ''}
                                    onChange={(event) => updateElevatorSelection(product.id, 'floors', event.target.value)}
                                  >
                                    <option value="">Selecciona</option>
                                    {floorNumbers(options).map((floors) => (
                                      <option key={floors} value={floors}>{floors} pisos</option>
                                    ))}
                                  </select>
                                </label>
                              </>
                            ) : (
                              <p className="quote-form-error" role="alert">
                                {elevatorOptionsError || 'Cargando configuración...'}
                              </p>
                            )}
                          </div>
                        )}
                      </div>
                      <div className="quote-product-action">
                        {isSelected ? (
                          <>
                            <label>
                              <span className="visually-hidden">Cantidad de {product.name}</span>
                              <input
                                type="number"
                                min="1"
                                step="any"
                                value={quantity}
                                onChange={(event) => updateQuantity(product.id, event.target.value)}
                                aria-label={`Cantidad de ${product.name}`}
                              />
                            </label>
                            <button
                              className="quote-remove-button"
                              type="button"
                              aria-label={`Quitar ${product.name}`}
                              title="Quitar producto"
                              onClick={() => removeProduct(product.id)}
                            >
                              <i className="fas fa-trash" aria-hidden="true" />
                            </button>
                          </>
                        ) : (
                          <button className="btn btn-outline quote-add-button" type="button" onClick={() => addProduct(product)}>
                            <i className="fas fa-plus" aria-hidden="true" />
                            Agregar
                          </button>
                        )}
                      </div>
                    </article>
                  );
                })}
              </div>
            </section>

            <aside className="quote-request-panel" aria-labelledby="quote-summary-title">
              <div className="quote-panel-title">
                <h3 id="quote-summary-title">Tu solicitud</h3>
                <span>{selectedItems.length}</span>
              </div>

              {selectedItems.length === 0 ? (
                <p className="quote-empty-state">Agrega productos del catálogo para comenzar.</p>
              ) : (
                <ul className="quote-selected-list">
                  {selectedItems.map((product) => (
                    <li key={product.id}>
                      <span>
                        {selectedProducts[product.id] || '0'} × {product.name}
                        {elevatorSummary(product)}
                      </span>
                      <button
                        type="button"
                        aria-label={`Quitar ${product.name} de la solicitud`}
                        onClick={() => removeProduct(product.id)}
                      >
                        <i className="fas fa-xmark" aria-hidden="true" />
                      </button>
                    </li>
                  ))}
                </ul>
              )}

              <form className="quote-contact-form" onSubmit={submitRequest}>
                <h4>Datos de contacto</h4>
                <label>
                  Nombre <span aria-hidden="true">*</span>
                  <input
                    type="text"
                    name="customerName"
                    autoComplete="name"
                    maxLength={180}
                    required
                    value={customerName}
                    onChange={(event) => setCustomerName(event.target.value)}
                  />
                </label>
                <label>
                  Correo electrónico
                  <input
                    type="email"
                    name="email"
                    autoComplete="email"
                    maxLength={254}
                    value={email}
                    onChange={(event) => setEmail(event.target.value)}
                  />
                </label>
                <label>
                  Teléfono
                  <input
                    type="tel"
                    name="phone"
                    autoComplete="tel"
                    maxLength={40}
                    value={phone}
                    onChange={(event) => setPhone(event.target.value)}
                  />
                </label>
                <p className="quote-contact-hint">Indica al menos un medio de contacto.</p>

                {formError && <p className="quote-form-error" role="alert">{formError}</p>}
                {quoteNumber ? (
                  <>
                    <p className="quote-form-success" role="status">
                      Recibimos tu solicitud. Nuestro equipo se pondrá en contacto contigo. Referencia: <strong>{quoteNumber}</strong>
                    </p>
                    <button className="btn btn-outline quote-submit-button" type="button" onClick={startNewQuote}>
                      <i className="fas fa-plus" aria-hidden="true" />
                      Nueva cotización
                    </button>
                  </>
                ) : (
                  <button className="btn btn-accent quote-submit-button" type="submit" disabled={submitting || selectedItems.length === 0}>
                    <i className={`fas ${submitting ? 'fa-spinner fa-spin' : 'fa-paper-plane'}`} aria-hidden="true" />
                    {submitting ? 'Enviando...' : 'Enviar solicitud'}
                  </button>
                )}
              </form>
            </aside>
          </div>
        </div>
      </section>
    </div>
  );
}
