const state = { page: 1, pageSize: 12, total: 0 };
const grid = document.getElementById('productGrid');

async function loadFilters() {
    const r = await fetch('/api/products/filters');
    const data = await r.json();
    fillSelect('categoryFilter', data.categories, 'Все категории');
    fillSelect('manufacturerFilter', data.manufacturers, 'Все производители');
}

function fillSelect(id, items, placeholder) {
    const el = document.getElementById(id);
    el.innerHTML = `<option value="">${placeholder}</option>` +
        items.map(i => `<option value="${i.id}">${escapeHtml(i.name)}</option>`).join('');
}

async function search(resetPage = true) {
    if (resetPage) state.page = 1;
    const params = new URLSearchParams({
        q: document.getElementById('searchInput').value,
        categoryId: document.getElementById('categoryFilter').value,
        manufacturerId: document.getElementById('manufacturerFilter').value,
        priceMin: document.getElementById('priceMin').value,
        priceMax: document.getElementById('priceMax').value,
        inStock: document.getElementById('inStockOnly').checked,
        color: document.getElementById('colorFilter').value,
        memory: document.getElementById('memoryFilter').value,
        page: state.page,
        pageSize: state.pageSize
    });
    // убираем пустые
    [...params.entries()].forEach(([k, v]) => { if (!v) params.delete(k); });

    grid.innerHTML = '<p class="loading">Загрузка...</p>';
    const res = await fetch('/api/products/search?' + params);
    const data = await res.json();
    state.total = data.total;
    render(data.items);
    renderPagination();
}

function render(items) {
    if (!items.length) {
        grid.innerHTML = '<p class="empty">Товары не найдены</p>';
        return;
    }
    grid.innerHTML = items.map(p => {
        const specs = safeJson(p.specs);
        const specLine = Object.entries(specs).map(([k, v]) =>
            `<span class="spec-badge">${escapeHtml(String(v))}</span>`).join('');
        const inStock = p.stock > 0;
        return `
      <div class="product-card">
        <img src="${p.imageUrl || '/img/no-image.png'}" alt="${escapeHtml(p.name)}"
             class="product-image" onerror="this.src='/img/no-image.png'">
        <div class="product-body">
          <h3 class="product-title">${escapeHtml(p.name)}</h3>
          <p class="product-model">${escapeHtml(p.manufacturer)} · ${escapeHtml(p.model)}</p>
          <p class="product-serial">S/N: ${escapeHtml(p.serialNumber)}</p>
          <div class="specs">${specLine}</div>
          <p class="product-price">${formatPrice(p.retailPrice)}</p>
          <p class="stock ${inStock ? 'in' : 'out'}">
            ${inStock ? 'В наличии' : 'Нет в наличии'}
          </p>
          <button class="btn-sell" ${inStock ? '' : 'disabled'}
                  onclick="openSaleModal(${p.id}, '${escapeHtml(p.name).replace(/'/g, '')}', '${escapeHtml(p.serialNumber)}', ${p.retailPrice})">
            Продать
          </button>
        </div>
      </div>`;
    }).join('');
}

function renderPagination() {
    const pages = Math.ceil(state.total / state.pageSize);
    const el = document.getElementById('pagination');
    if (pages <= 1) { el.innerHTML = ''; return; }
    let html = '';
    for (let i = 1; i <= pages; i++) {
        html += `<button class="page-btn ${i === state.page ? 'active' : ''}"
              onclick="gotoPage(${i})">${i}</button>`;
    }
    el.innerHTML = html;
}

function gotoPage(p) { state.page = p; search(false); }

function formatPrice(v) {
    return new Intl.NumberFormat('ru-RU', { style: 'currency', currency: 'RUB', maximumFractionDigits: 0 }).format(v);
}
function escapeHtml(s) {
    return String(s ?? '').replace(/[&<>"']/g, c =>
        ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' }[c]));
}
function safeJson(s) { try { return JSON.parse(s || '{}'); } catch { return {}; } }

// debounce поиска
let t;
document.getElementById('searchInput').addEventListener('input', () => {
    clearTimeout(t); t = setTimeout(() => search(), 350);
});
document.querySelectorAll('.filter-input').forEach(el =>
    el.addEventListener('change', () => search()));

loadFilters().then(() => search());