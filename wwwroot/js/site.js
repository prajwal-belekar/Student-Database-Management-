/* ── Theme Management ───────────────────────────────────── */
(function () {
  // Load saved theme or default to dark
  const saved = localStorage.getItem('edutrack-theme') || 'dark';
  document.documentElement.setAttribute('data-theme', saved);
})();

function toggleTheme() {
  const html = document.documentElement;
  const current = html.getAttribute('data-theme') || 'dark';
  const next = current === 'dark' ? 'light' : 'dark';
  html.setAttribute('data-theme', next);
  localStorage.setItem('edutrack-theme', next);
  updateToggleIcon(next);
}

function updateToggleIcon(theme) {
  const btn = document.getElementById('theme-toggle-btn');
  const icon = document.getElementById('theme-toggle-icon');
  if (!btn) return;
  if (icon) {
    icon.className = theme === 'dark' ? 'fa-solid fa-sun' : 'fa-solid fa-moon';
  }
  btn.setAttribute('aria-label', theme === 'dark' ? 'Switch to light mode' : 'Switch to dark mode');
}

/* ── Auto-hide toasts after 4s ──────────────────────────── */
document.addEventListener('DOMContentLoaded', () => {
  // Sync toggle icon with current theme
  const theme = document.documentElement.getAttribute('data-theme') || 'dark';
  updateToggleIcon(theme);

  // Hide toasts
  document.querySelectorAll('.toast').forEach(t => {
    setTimeout(() => { t.style.opacity = '0'; t.style.transition = 'opacity .4s'; setTimeout(() => t.style.display = 'none', 400); }, 4000);
  });
});

/* ── Chart helpers ──────────────────────────────────────── */
const PALETTE_DARK  = ['#2f81f7','#3fb950','#d29922','#f85149','#a371f7','#39c5cf','#ff8c00','#e040fb'];
const PALETTE_LIGHT = ['#2563eb','#16a34a','#b45309','#dc2626','#7c3aed','#0891b2','#d97706','#9333ea'];

function getPalette() {
  return document.documentElement.getAttribute('data-theme') === 'light' ? PALETTE_LIGHT : PALETTE_DARK;
}
function getChartTextColor() {
  return document.documentElement.getAttribute('data-theme') === 'light' ? '#64748b' : '#7d8590';
}
function getChartGridColor() {
  return document.documentElement.getAttribute('data-theme') === 'light' ? '#e2e8f0' : '#21262d';
}

function makeChart(id, type, labels, data, label) {
  const ctx = document.getElementById(id);
  if (!ctx) return;
  const pal = getPalette();
  const textColor = getChartTextColor();
  const gridColor = getChartGridColor();
  return new Chart(ctx, {
    type,
    data: {
      labels,
      datasets: [{
        label: label || '',
        data,
        backgroundColor: pal.slice(0, labels.length),
        borderColor: type === 'bar' ? pal.slice(0, labels.length) : 'transparent',
        borderRadius: type === 'bar' ? 6 : 0,
        borderWidth: type === 'bar' ? 0 : 2,
      }]
    },
    options: {
      responsive: true,
      maintainAspectRatio: false,
      plugins: {
        legend: {
          labels: { color: textColor, font: { size: 11 } },
          position: type === 'bar' ? 'top' : 'bottom',
        }
      },
      scales: type === 'bar' ? {
        x: { ticks: { color: textColor }, grid: { color: gridColor } },
        y: { ticks: { color: textColor }, grid: { color: gridColor }, beginAtZero: true }
      } : {}
    }
  });
}

function initDashboardCharts(courses, years) {
  if (courses && Object.keys(courses).length > 0)
    makeChart('courseChart', 'doughnut', Object.keys(courses), Object.values(courses), 'Students');
  if (years && Object.keys(years).length > 0)
    makeChart('yearChart', 'bar', Object.keys(years).map(y => 'Year ' + y), Object.values(years), 'Students');
}

function initStatsCharts(courses, years, genders) {
  if (courses && Object.keys(courses).length > 0)
    makeChart('courseBarChart', 'bar', Object.keys(courses), Object.values(courses), 'Students');
  if (years && Object.keys(years).length > 0)
    makeChart('yearPieChart', 'doughnut', Object.keys(years).map(y => 'Year ' + y), Object.values(years));
  if (genders && Object.keys(genders).length > 0)
    makeChart('genderChart', 'pie', Object.keys(genders), Object.values(genders));
}
