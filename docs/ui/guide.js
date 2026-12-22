'use strict';

const get = id => document.getElementById(id);
const css = getComputedStyle(document.documentElement);
const hex = name => css.getPropertyValue('--' + name).trim();
const families = {grey: 'Grey', primary: 'Primary', red: 'Error', warning: 'Warning', success: 'Success'};
const shades = [50, 100, 200, 300, 400, 500, 600, 700, 800, 900];

function luminance(value) {
    const [r, g, b] = value.slice(1).match(/../g).map(part => {
        const v = parseInt(part, 16) / 255;
        return v <= .04045 ? v / 12.92 : ((v + .055) / 1.055) ** 2.4;
    });
    return .2126 * r + .7152 * g + .0722 * b;
}

function contrast(fg, bg) {
    const a = luminance(hex(fg));
    const b = luminance(hex(bg));
    return (Math.max(a, b) + .05) / (Math.min(a, b) + .05);
}

let timer;
async function copyColor(name) {
    const value = hex(name);
    try {
        await navigator.clipboard.writeText(value);
        get('toast').textContent = 'Copied ' + value + ' · ' + name;
        clearTimeout(timer);
        timer = setTimeout(() => get('toast').textContent = '', 2100);
    } catch {
        window.prompt('Copy ' + name, value);
    }
}

for (const name of ['white', 'black']) {
    for (const key of ['fg', 'bg']) get(key).add(new Option(name, name));
}
for (const [family, title] of Object.entries(families)) {
    const article = document.createElement('article');
    article.className = 'scale';
    article.innerHTML = '<h2><i class="dot" style="--chip:var(--' + family + '-500)"></i>' + title + '</h2>';
    for (const shade of shades) {
        const name = family + '-' + shade;
        const swatch = document.createElement('button');
        swatch.className = 'swatch';
        swatch.dataset.shade = shade;
        swatch.dataset.color = name;
        swatch.style.setProperty('--chip', hex(name));
        const ink = contrast('white', name) >= 4.5 ? 'white' : 'black';
        swatch.style.setProperty('--ink', hex(ink));
        swatch.title = name + ' · ' + contrast(ink, name).toFixed(2) + ':1 with ' + ink;
        swatch.setAttribute('aria-label', 'Copy ' + name + ' ' + hex(name));
        swatch.innerHTML = '<b>' + shade + '</b><span>' + hex(name) + '</span>';
        swatch.onclick = () => copyColor(name);
        article.append(swatch);
        for (const key of ['fg', 'bg']) get(key).add(new Option(name, name));
    }
    get('scales').append(article);
}

const pairs = [
    ['Heading', 'grey-900', 'white'],
    ['Body', 'grey-800', 'white'],
    ['Helper text', 'grey-600', 'grey-50'],
    ['Link', 'primary-700', 'white'],
    ['Primary button', 'white', 'primary-500'],
    ['Hover', 'white', 'primary-600'],
    ['Pressed', 'white', 'primary-700'],
    ['Disabled', 'grey-700', 'grey-100'],
    ['Input border', 'grey-500', 'white'],
    ['Focus ring', 'primary-600', 'grey-50'],
    ['Information', 'primary-800', 'primary-50'],
    ['Error', 'red-800', 'red-50'],
    ['Warning', 'warning-800', 'warning-50'],
    ['Success', 'success-800', 'success-50']
];
const chip = name => '<td><i class="dot" style="--chip:var(--' + name + ')"></i>' + name + '</td>';
for (const [label, fg, bg] of pairs) {
    const row = document.createElement('tr');
    row.innerHTML = '<td>' + label + '</td>' + chip(fg) + chip(bg) +
        '<td>' + contrast(fg, bg).toFixed(2) + ':1</td>';
    get('pairs').append(row);
}

function check() {
    const fg = get('fg').value;
    const bg = get('bg').value;
    const ratio = contrast(fg, bg);
    get('sample').style.color = hex(fg);
    get('sample').style.backgroundColor = hex(bg);
    get('ratio').textContent = ratio.toFixed(2) + ':1';
    get('assessment').textContent = ratio >= 4.5 ? 'Passes for normal text' :
        ratio >= 3 ? 'Large text and controls only' : 'Below 3:1';
}
get('fg').value = 'white';
get('bg').value = 'primary-500';
get('fg').onchange = get('bg').onchange = check;
get('swap').onclick = () => {
    [get('fg').value, get('bg').value] = [get('bg').value, get('fg').value];
    check();
};
check();

const initial = ['101', '102', '103', '104', '105', '106', '201', '202', '203', '204', '205', '206'];
let rooms = initial.slice();
let manager = true;
const title = document.querySelector('.hotel-heading h2');
const hint = get('hint').textContent;
const instruction = get('instruction').textContent;
const icons = {success: '✓', info: 'i'};

function announce(state, message) {
    const target = get('room-status');
    target.replaceChildren();
    if (!message) return;
    const notice = document.createElement('div');
    notice.className = 'notice ' + state;
    const icon = document.createElement('i');
    icon.setAttribute('aria-hidden', 'true');
    icon.textContent = icons[state];
    notice.append(icon, document.createTextNode(message));
    target.append(notice);
}

function renderRooms() {
    get('create').hidden = true;
    get('tiles').hidden = false;
    get('add').hidden = !manager;
    get('refresh').hidden = false;
    get('instruction').textContent = manager ? instruction : 'Viewers can open details but cannot add rooms.';
    title.textContent = 'Rooms';
    announce();
    get('tiles').replaceChildren();
    for (const number of rooms) {
        const tile = document.createElement('button');
        tile.className = 'tile';
        tile.setAttribute('aria-pressed', 'false');
        tile.innerHTML = '<span><span class="caption">Room</span></span>' +
            '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.8" aria-hidden="true"><path d="m9 6 6 6-6 6"/></svg>';
        tile.firstChild.append(document.createTextNode(number));
        tile.onclick = () => {
            const show = tile.getAttribute('aria-pressed') !== 'true';
            for (const other of get('tiles').children) other.setAttribute('aria-pressed', 'false');
            tile.setAttribute('aria-pressed', String(show));
            announce('info', show ? 'Room details · Room number ' + number : '');
        };
        get('tiles').append(tile);
    }
}
const roles = document.querySelectorAll('[data-role]');
for (const button of roles) {
    button.onclick = () => {
        for (const role of roles) role.setAttribute('aria-pressed', String(role === button));
        manager = button.dataset.role === 'Manager';
        renderRooms();
    };
}
function clearError() {
    get('number').removeAttribute('aria-invalid');
    get('hint').textContent = hint;
}
get('reset').onclick = () => {
    rooms = initial.slice();
    renderRooms();
    announce('info', 'Sample rooms restored.');
};
get('refresh').onclick = () => {
    renderRooms();
    announce('info', 'Directory refreshed. Showing ' + rooms.length + ' rooms.');
};
get('add').onclick = () => {
    if (!manager) return;
    clearError();
    announce();
    get('tiles').hidden = get('add').hidden = true;
    get('refresh').hidden = true;
    get('create').hidden = false;
    get('number').value = '';
    title.textContent = 'Add room';
    get('instruction').textContent = 'Try 101 to see a duplicate, or 303 to create a room.';
    get('number').focus();
};
get('cancel').onclick = () => {
    renderRooms();
    get('add').focus();
};
get('number').oninput = clearError;
get('create').onsubmit = event => {
    event.preventDefault();
    if (!manager) return;
    const field = get('number');
    const value = field.value.trim().toUpperCase();
    const duplicate = rooms.includes(value);
    if (!value || value.length > 32 || duplicate) {
        field.setAttribute('aria-invalid', 'true');
        get('hint').textContent = duplicate ? 'This room number is already in use.' : 'Enter 1 to 32 characters.';
        field.focus();
        return;
    }
    rooms.push(value);
    rooms.sort();
    renderRooms();
    get('add').focus();
    announce('success', 'Room ' + value + ' created.');
};
renderRooms();

const links = document.querySelectorAll('nav a');
function updateNavigation() {
    let current = links[0];
    for (const link of links) {
        if (document.querySelector(link.hash).getBoundingClientRect().top <= 135) current = link;
    }
    if (window.innerHeight + window.scrollY >= document.documentElement.scrollHeight - 2) current = links[links.length - 1];
    for (const link of links) {
        if (link === current) link.setAttribute('aria-current', 'location');
        else link.removeAttribute('aria-current');
    }
}
addEventListener('scroll', updateNavigation, {passive: true});
addEventListener('resize', updateNavigation);
updateNavigation();
