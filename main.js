// The original static preview also runs directly under python -m http.server.
const params = new URLSearchParams(location.search);
if (params.get('demo') === '1' || (!import.meta.env?.MODE && !params.has('live'))) {
  document.querySelector('.demo-login').hidden = false;
  document.body.classList.remove('session-page');
  await import('./app.js');
} else {
  const { startSession } = await import('./screens/account.js');
  startSession();
}
