const PAGES = [
  { href: "index.html", title: "Обзор", group: "Начало" },
  { href: "architecture.html", title: "Архитектура и состояние", group: "Начало" },
  { href: "defs.html", title: "Дефы: устройство и загрузка", group: "Данные" },
  { href: "rules.html", title: "Правила мира (Rules)", group: "Данные" },
  { href: "mercenaries.html", title: "Генерация наёмников", group: "Персонажи" },
  { href: "classes-races.html", title: "Классы и расы", group: "Персонажи" },
  { href: "perks.html", title: "Перки и прокачка", group: "Персонажи" },
  { href: "items.html", title: "Предметы", group: "Вещи" },
  { href: "loot.html", title: "Лут и свойства вещей", group: "Вещи" },
  { href: "dungeons.html", title: "Генерация подземелий", group: "Мир" },
  { href: "enemies.html", title: "Враги", group: "Мир" },
  { href: "quests.html", title: "Вылазки и задания", group: "Мир" },
  { href: "combat.html", title: "Бой, умения, статусы", group: "Бой" },
  { href: "adding.html", title: "Как добавлять и настраивать", group: "Практика" }
];

function currentFile() {
  const path = location.pathname.replace(/\\/g, "/");
  const name = path.split("/").pop();
  return name || "index.html";
}

function renderNav() {
  const nav = document.getElementById("nav");
  if (!nav) return;
  const here = currentFile();
  let html = "";
  let group = "";
  for (const page of PAGES) {
    if (page.group !== group) {
      group = page.group;
      html += `<div class="nav-group">${group}</div>`;
    }
    const active = page.href === here ? " active" : "";
    html += `<a class="${active.trim()}" href="${page.href}">${page.title}</a>`;
  }
  nav.innerHTML = html;
}

function renderPager() {
  const pager = document.getElementById("pager");
  if (!pager) return;
  const here = currentFile();
  const i = PAGES.findIndex(p => p.href === here);
  const prev = i > 0 ? PAGES[i - 1] : null;
  const next = i >= 0 && i < PAGES.length - 1 ? PAGES[i + 1] : null;
  pager.innerHTML =
    (prev ? `<a href="${prev.href}">← ${prev.title}</a>` : "<span></span>") +
    (next ? `<a href="${next.href}">${next.title} →</a>` : "<span></span>");
}

function bindSearch() {
  const input = document.getElementById("search");
  if (!input) return;
  input.addEventListener("input", () => {
    const q = input.value.trim().toLowerCase();
    document.querySelectorAll("#nav a").forEach(a => {
      a.style.display = !q || a.textContent.toLowerCase().includes(q) ? "" : "none";
    });
  });
}

function bindMenu() {
  const btn = document.getElementById("menuBtn");
  const side = document.querySelector(".sidebar");
  if (!btn || !side) return;
  btn.addEventListener("click", () => side.classList.toggle("open"));
}

document.addEventListener("DOMContentLoaded", () => {
  renderNav();
  renderPager();
  bindSearch();
  bindMenu();
});
