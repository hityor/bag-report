const timeZone = 'Asia/Krasnoyarsk';
const dateParts = new Intl.DateTimeFormat('ru-RU', {
  year: 'numeric', month: '2-digit', day: '2-digit', timeZone,
});
const dateLabel = new Intl.DateTimeFormat('ru-RU', {
  year: 'numeric', month: 'long', day: 'numeric', timeZone,
});

export function today() {
  const { year, month, day } = Object.fromEntries(dateParts.formatToParts().map(({ type, value }) => [type, value]));
  return `${year}-${month}-${day}`;
}

export function isAllowedDeadline(value) {
  if (!/^\d{4}-\d{2}-\d{2}$/.test(value) || value < today()) return false;
  const date = new Date(value);
  return !Number.isNaN(date.getTime()) && date.toISOString().slice(0, 10) === value;
}

export function formatDeadline(value) {
  return value ? dateLabel.format(new Date(value)).replace(/ г\.$/, '') : 'Не установлен';
}
