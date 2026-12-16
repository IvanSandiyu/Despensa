export type CsvValue = string | number | boolean | null | undefined;

function escaparValor(valor: CsvValue): string {
  if (valor === null || valor === undefined) {
    return '';
  }

  const texto = String(valor);
  if (/[";\r\n]/.test(texto)) {
    return `"${texto.replace(/"/g, '""')}"`;
  }

  return texto;
}

export function generarCsv(
  encabezados: string[],
  filas: CsvValue[][],
  delimitador = ';'
): string {
  const lineas = [encabezados, ...filas].map((fila) =>
    fila.map(escaparValor).join(delimitador)
  );

  return `\uFEFF${lineas.join('\r\n')}\r\n`;
}

export function descargarCsv(
  nombreArchivo: string,
  encabezados: string[],
  filas: CsvValue[][]
): void {
  const contenido = generarCsv(encabezados, filas);
  const blob = new Blob([contenido], { type: 'text/csv;charset=utf-8;' });
  const url = URL.createObjectURL(blob);
  const enlace = document.createElement('a');

  enlace.href = url;
  enlace.download = nombreArchivo.toLowerCase().endsWith('.csv')
    ? nombreArchivo
    : `${nombreArchivo}.csv`;
  enlace.style.display = 'none';

  document.body.appendChild(enlace);
  enlace.click();
  document.body.removeChild(enlace);

  setTimeout(() => URL.revokeObjectURL(url), 0);
}

export function sufijoFechaLocal(fecha = new Date()): string {
  const anio = fecha.getFullYear();
  const mes = String(fecha.getMonth() + 1).padStart(2, '0');
  const dia = String(fecha.getDate()).padStart(2, '0');
  return `${anio}-${mes}-${dia}`;
}
