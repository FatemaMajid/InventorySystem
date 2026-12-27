import { useRef, useState } from "react";
import { useLanguage } from "../../../../../context/useLanguage";
import Icon from "../../../../../components/UI/Icon/Icon";
import styles from "./InventoryFileUpload.module.css";

const MAX_FILE_SIZE = 20 * 1024 * 1024;

function InventoryFileUpload({
  title,
  description,
  file,
  onFileChange,
  preview,
  previewing,
  previewError = false,
}) {
  const { translations } = useLanguage();
  const t = translations.inventory;
  const inputRef = useRef(null);
  const [error, setError] = useState("");
  const details = preview?.preview ?? preview;
  const rows = Array.isArray(details?.rows) ? details.rows : [];
  const invalidRows = rows.filter((row) => row.isValid === false);
  const hasValidationError = previewError || preview?.isValid === false || (details?.errorRows ?? 0) > 0;
  const visibleErrors = invalidRows.filter((row) => Array.isArray(row.errors) && row.errors.length > 0).slice(0, 20);

  const handleFile = (selectedFile) => {
    if (!selectedFile) return;

    const fileName = selectedFile.name.toLowerCase();
    const validExtension = fileName.endsWith(".xlsx");

    if (!validExtension) {
      setError(t.invalidExcelFile);
      onFileChange(null);
      return;
    }

    if (selectedFile.size > MAX_FILE_SIZE) {
      setError(t.fileTooLarge);
      onFileChange(null);
      return;
    }

    setError("");
    onFileChange(selectedFile);
  };

  const handleInputChange = (event) => {
    handleFile(event.target.files?.[0]);
  };

  const handleDrop = (event) => {
    event.preventDefault();
    handleFile(event.dataTransfer.files?.[0]);
  };

  const handleRemove = () => {
    setError("");
    onFileChange(null);

    if (inputRef.current) {
      inputRef.current.value = "";
    }
  };

  return (
    <section className={styles.card}>
      <div className={styles.header}>
        <h3>{title}</h3>
        <p>{description}</p>
      </div>

      <div
        className={styles.dropZone}
        onDragOver={(event) => event.preventDefault()}
        onDrop={handleDrop}
      >
        {!file ? (
          <>
            <div className={styles.uploadIcon}>
              <Icon name="arrowUp" size={22} />
            </div>
            <strong>{t.dropFile}</strong>
            <span>{t.or}</span>
            <button
              type="button"
              className={styles.chooseButton}
              onClick={() => inputRef.current?.click()}
            >
              {t.chooseFile}
            </button>
            <input
              ref={inputRef}
              type="file"
              accept=".xlsx"
              hidden
              onChange={handleInputChange}
            />
          </>
        ) : (
          <div className={styles.selectedFile}>
            <div className={styles.fileIcon}>
              <Icon name="clipboard" size={20} />
            </div>

            <div className={styles.fileInfo}>
              <strong>{file.name}</strong>
              <span>
                {(file.size / 1024 / 1024).toFixed(2)} MB
              </span>
            </div>

            <button
              type="button"
              className={styles.removeButton}
              onClick={handleRemove}
              disabled={previewing}
              aria-label={t.removeFile}
            >
              <Icon name="close" size={17} />
            </button>
          </div>
        )}

        {previewing && (
          <div className={styles.previewLoading}>
            <span className={styles.spinner} />
            <span>{t.checkingFile}</span>
          </div>
        )}

        {!previewing && preview && (
          <div className={styles.preview}>
            <div className={`${styles.previewHeader} ${hasValidationError ? styles.invalidHeader : ""}`}>
              <span className={`${styles.successIcon} ${hasValidationError ? styles.invalidIcon : ""}`}>
                <Icon name={hasValidationError ? "close" : "tick"} size={13} />
              </span>
              <strong>{hasValidationError ? t.previewError : details?.totalRows === 0 ? t.emptyWarehouseValidated : t.fileValidated}</strong>
            </div>

            <div className={styles.stats}>
              <div>
                <span>{t.totalRows}</span>
                <strong>{details?.totalRows ?? "—"}</strong>
              </div>
              <div>
                <span>{t.validRows}</span>
                <strong>{details?.validRows ?? "—"}</strong>
              </div>
              <div>
                <span>{t.errorRows}</span>
                <strong>{details?.errorRows ?? "—"}</strong>
              </div>
            </div>
            {hasValidationError && (
              <div className={styles.validationErrors} role="alert">
                {visibleErrors.length > 0 ? (
                  <ul>
                    {visibleErrors.map((row, index) => (
                      <li key={`${row.rowNumber}-${index}`}>
                        <strong>#{row.rowNumber}</strong>: {row.errors.join("، ")}
                      </li>
                    ))}
                  </ul>
                ) : (
                  <p>{t.previewError}</p>
                )}
              </div>
            )}
          </div>
        )}

        {error && (
          <div className={styles.error}>
            {error}
          </div>
        )}
      </div>
    </section>
  );
}

export default InventoryFileUpload;
