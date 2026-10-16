// Fills in placeholders in a text from the dictionaries:
//   fill("Showing {visible} of {total}", { visible: 5, total: 20 })  →  "Showing 5 of 20"
// A placeholder without a value is left as it is, so a missing value is easy to spot on the page.
// No imports and no React, so both server and client components can use it.
export function fill(template: string, values: Record<string, string | number>): string {
  return template.replace(/\{(\w+)\}/g, (placeholder, key: string) =>
    key in values ? String(values[key]) : placeholder,
  );
}
