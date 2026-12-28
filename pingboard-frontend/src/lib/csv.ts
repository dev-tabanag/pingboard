// Turns table rows into a CSV file and downloads it.

export type CsvColumn<T> = { header: string; value: (row: T) => string | number | boolean | null | undefined }

// A cell starting with = + - @ is run as a formula by Excel, so a user named "=HYPERLINK(...)" could attack the admin
// who opens the export. A leading apostrophe makes it plain text.
const cell = (raw: string | number | boolean | null | undefined) => {
  let text = raw === null || raw === undefined ? '' : String(raw)
  if (/^[=+\-@\t\r]/.test(text)) text = `'${text}`
  return /[",\r\n]/.test(text) ? `"${text.replace(/"/g, '""')}"` : text
}

export const toCsv = <T,>(columns: CsvColumn<T>[], rows: T[]) =>
  [columns.map((column) => cell(column.header)).join(','), ...rows.map((row) => columns.map((column) => cell(column.value(row))).join(','))].join('\r\n')

export function downloadCsv(filename: string, csv: string) {
  // The BOM makes Excel read the file as UTF-8.
  const url = URL.createObjectURL(new Blob(['\uFEFF', csv], { type: 'text/csv;charset=utf-8' }))
  const link = document.createElement('a')
  link.href = url
  link.download = filename
  link.click()
  URL.revokeObjectURL(url)
}
