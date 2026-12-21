import { useLanguage } from "../../../../../context/useLanguage";
import { useInventorySession } from "../../../../../context/useInventorySession";
import { useNavigate } from "react-router-dom";
import Icon from "../../../../../components/UI/Icon/Icon";
import LoadingState from "../../../../../components/UI/Loading/LoadingState/LoadingState";
import EmptyState from "../../../../../components/UI/EmptyState/EmptyState";
import ErrorState from "../../../../../components/UI/ErrorState/ErrorState";
import styles from "./SessionsTable.module.css";

function SessionsTable({
  sessions = [],
  loading = false,
  error = "",
  onRetry,
  onEdit,
  onDelete,
  canEdit = false,
  canDelete = false,
}) {
  const { translations, direction } = useLanguage();
  const { setActiveSession } = useInventorySession();
  const navigate = useNavigate();
  const t = translations.inventorySessions;

  const openSession = (session) => {
    setActiveSession(session);
    navigate("/dashboard");
  };

  const statusLabel = (status) => {
    if (status === "Completed") {
      return t.completed;
    }

    if (status === "InProgress") {
      return t.inProgress;
    }

    if (status === "Cancelled") {
      return t.cancelled;
    }

    return status || "—";
  };

  const formatDate = (date) => {
    if (!date) {
      return "—";
    }

    const utcDate = new Date(
      date.endsWith("Z")
        ? date
        : `${date}Z`
    );

    return utcDate.toLocaleString("en-US", {
      year: "numeric",
      month: "short",
      day: "2-digit",
      hour: "2-digit",
      minute: "2-digit",
    });
  };

  const renderState = () => {
    if (loading) {
      return (
        <div className={styles.state}>
          <LoadingState message={t.loading} />
        </div>
      );
    }

    if (error) {
      return (
        <div className={styles.state}>
          <ErrorState
            message={error}
            onRetry={onRetry}
          />
        </div>
      );
    }

    if (sessions.length === 0) {
      return (
        <div className={styles.state}>
          <EmptyState message={t.noSessions} />
        </div>
      );
    }

    return null;
  };

  return (
    <section
      className={styles.card}
      dir={direction}
    >
      <div className={styles.header}>
        <div>
          <h2 className={styles.title}>
            {t.sessionsList}
          </h2>
          <p className={styles.description}>
            {t.sessionsListDescription}
          </p>
        </div>
      </div>

      {loading ||
        error ||
        sessions.length === 0 ? (
        renderState()
      ) : (
        <div className={styles.tableWrapper}>
          <table className={styles.table}>
            <thead>
              <tr>
                <th>{t.sessionId}</th>
                <th>{t.date}</th>
                <th>{t.branch}</th>
                <th>{t.store}</th>
                <th>{t.inventoryType}</th>
                <th>{t.status}</th>
                <th>{t.items}</th>
                <th>{t.actions}</th>
              </tr>
            </thead>

            <tbody>
              {sessions.map((session) => (
                <tr key={session.id}>
                  <td className={styles.sessionId}>
                    {session.sessionNumber}
                  </td>

                  <td>
                    {formatDate(
                      session.inventoryDate
                    )}
                  </td>

                  <td>
                    {session.branchName || "—"}
                  </td>

                  <td>
                    {session.storeName || "—"}
                  </td>

                  <td>
                    {({ SemiAnnual: t.semiAnnual, Annual: t.annual, 1: t.semiAnnual, 2: t.annual })[session.inventoryType] || "—"}
                  </td>

                  <td>
                    <span
                      className={`${styles.status} ${styles[
                        session.status
                        ] || ""
                        }`}
                    >
                      {statusLabel(
                        session.status
                      )}
                    </span>
                  </td>

                  <td>
                    {Number(
                      session.totalItems || 0
                    ).toLocaleString("en-US")}
                  </td>

                  <td>
                    <button
                      type="button"
                      className={
                        styles.actionButton
                      }
                      onClick={() =>
                        openSession(session)
                      }
                      title={t.view}
                      aria-label={t.view}
                    >
                      <Icon
                        name="eye"
                        size={17}
                      />
                    </button>
                    {canEdit && <button type="button" className={styles.actionButton} onClick={() => onEdit(session)} title={t.editSession} aria-label={t.editSession}><Icon name="edit" size={17} /></button>}
                    {canDelete && <button type="button" className={styles.actionButton} onClick={() => onDelete(session)} title={t.deleteSession} aria-label={t.deleteSession}><Icon name="deleteIcon" size={17} /></button>}
                  </td>
                </tr>
              ))}
            </tbody>
          </table>
        </div>
      )}
    </section>
  );
}

export default SessionsTable;
