-- Eliminar columnas innecesarias de la tabla Entrada
ALTER TABLE Entrada 
DROP COLUMN QR,
DROP COLUMN Anulada,
DROP COLUMN Usada;
