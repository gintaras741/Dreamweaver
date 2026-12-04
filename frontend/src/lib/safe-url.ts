// URL rules shared by forms and the article renderer (see SPEC §7.3.1, XSS).

/** Links inside article text: http(s), mailto, or a path on this site. Never javascript: or data:. */
export function isSafeHref(url: string): boolean {
  const value = url.trim();
  if (value.startsWith('/') && !value.startsWith('//')) return true;
  if (value.startsWith('#')) return true;
  return /^(https?:\/\/|mailto:)/i.test(value);
}

/** Cover images: http(s) URL or a path starting with '/', the same rule the API enforces. */
export function isSafeImageUrl(url: string): boolean {
  const value = url.trim();
  return (value.startsWith('/') && !value.startsWith('//')) || /^https?:\/\//i.test(value);
}
