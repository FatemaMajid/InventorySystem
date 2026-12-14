import { useCallback, useEffect, useState } from "react";
import { useLanguage } from "../../context/LanguageContext";
import { getInventorySessions, updateInventorySession, replaceInventorySessionExcel, deleteInventorySession } from "../../services/inventorySessionService";
import { hasPermission } from "../../services/permissionService";
import { getBranches, getStores } from "../../services/masterDataService";
import SessionHeader from "../../components/InventorySessions/SessionHeader/SessionHeader";
import SessionStats from "../../components/InventorySessions/SessionStats/SessionStats";
import SessionFilters from "../../components/InventorySessions/SessionFilters/SessionFilters";
import SessionsTable from "../../components/InventorySessions/SessionsTable/SessionsTable";
import Pagination from "../../components/UI/Pagination/Pagination";
import ErrorState from "../../components/UI/ErrorState/ErrorState";
import styles from "./InventorySessions.module.css";

function InventorySessions() {
    const { translations, direction } = useLanguage();
    const t = translations.inventorySessions;
    const canEdit = hasPermission("InventorySession.Edit");
    const canDelete = hasPermission("InventorySession.Delete");
    const [editing, setEditing] = useState(null);
    const [inventoryType, setInventoryType] = useState("1");
    const [inventoryDate, setInventoryDate] = useState("");
    const [beforeFile, setBeforeFile] = useState(null);
    const [afterFile, setAfterFile] = useState(null);
    const [busy, setBusy] = useState(false);
    const [actionError, setActionError] = useState("");
    const [actionMessage, setActionMessage] = useState("");


    const [sessions, setSessions] = useState([]);
    const [branches, setBranches] = useState([]);
    const [stores, setStores] = useState([]);
    const [stats, setStats] = useState({
        total: 0,
        active: 0,
        completed: 0,
    });
    const [filters, setFilters] = useState({
        branchId: "",
        storeId: "",
        status: "",
        sessionNumber: "",
        inventoryType: "",
    });
    const [page, setPage] = useState(1);
    const [pageSize, setPageSize] = useState(20);
    const [totalItems, setTotalItems] = useState(0);
    const [totalPages, setTotalPages] = useState(1);
    const [loadingSessions, setLoadingSessions] = useState(false);
    const [loadingStats, setLoadingStats] = useState(false);
    const [loadingMasterData, setLoadingMasterData] = useState(false);
    const [sessionsError, setSessionsError] = useState("");
    const [masterDataError, setMasterDataError] = useState("");

    const fetchSessions = useCallback(async () => {
        try {
            setLoadingSessions(true);
            setSessionsError("");

            const response = await getInventorySessions({
                pageNumber: page,
                pageSize,
                ...filters,
            });

            const data = response?.data ?? response;
            const items = data?.items ?? [];
            const count = Number(data?.totalCount ?? 0);

            setSessions(items);
            setTotalItems(count);
            setTotalPages(
                data?.totalPages ??
                Math.max(
                    1,
                    Math.ceil(count / pageSize)
                )
            );
        } catch (error) {
            console.error(
                "Failed to load inventory sessions:",
                error
            );

            setSessions([]);
            setTotalItems(0);
            setTotalPages(1);
            setSessionsError(
                error?.message ||
                t.loadError
            );
        } finally {
            setLoadingSessions(false);
        }
    }, [
        page,
        pageSize,
        filters,
        t.loadError,
    ]);

    const fetchStats = useCallback(async () => {
        try {
            setLoadingStats(true);

            const response = await getInventorySessions({
                pageNumber: 1,
                pageSize: 300,
            });

            const data = response?.data ?? response;
            const all = data?.items ?? [];

            const limit = new Date();

            limit.setDate(
                limit.getDate() - 15
            );

            setStats({
                total: Number(
                    data?.totalCount ??
                    all.length
                ),
                active: all.filter(
                    (session) =>
                        session.inventoryDate &&
                        new Date(
                            session.inventoryDate
                        ) >= limit
                ).length,
                completed: all.filter(
                    (session) =>
                        session.status ===
                        "Completed"
                ).length,
            });
        } catch (error) {
            console.error(
                "Failed to load inventory session statistics:",
                error
            );
        } finally {
            setLoadingStats(false);
        }
    }, []);

    const fetchMasterData = useCallback(async () => {
        try {
            setLoadingMasterData(true);
            setMasterDataError("");

            const [
                branchesResponse,
                storesResponse,
            ] = await Promise.all([
                getBranches(),
                getStores(),
            ]);

            const branchData =
                branchesResponse?.data ??
                branchesResponse;

            const storeData =
                storesResponse?.data ??
                storesResponse;

            setBranches(
                Array.isArray(branchData)
                    ? branchData
                    : branchData?.items ?? []
            );

            setStores(
                Array.isArray(storeData)
                    ? storeData
                    : storeData?.items ?? []
            );
        } catch (error) {
            console.error(
                "Failed to load inventory session filters:",
                error
            );

            setBranches([]);
            setStores([]);

            setMasterDataError(
                error?.message || ""
            );
        } finally {
            setLoadingMasterData(false);
        }
    }, []);

    useEffect(() => {
        fetchSessions();
    }, [fetchSessions]);

    useEffect(() => {
        fetchStats();
    }, [fetchStats]);

    useEffect(() => {
        fetchMasterData();
    }, [fetchMasterData]);

    const handleFiltersChange = (changes) => {
        setFilters((previous) => ({
            ...previous,
            ...changes,
        }));

        setPage(1);
    };

    const handlePageSizeChange = (size) => {
        setPageSize(Number(size));
        setPage(1);
    };

    const openEdit = (session) => {
        setEditing(session);
        setInventoryType(String(session.inventoryType === "Annual" || session.inventoryType === 2 ? 2 : 1));
        setInventoryDate(session.inventoryDate ? session.inventoryDate.slice(0, 10) : "");
        setBeforeFile(null);
        setAfterFile(null);
        setActionError("");
        setActionMessage("");
    };
    useEffect(() => {
        if (!editing) return;
        const onKeyDown = event => {
            if (event.key === "Escape" && !busy) setEditing(null);
        };
        document.addEventListener("keydown", onKeyDown);
        return () => document.removeEventListener("keydown", onKeyDown);
    }, [editing, busy]);
    const refresh = async () => { await Promise.all([fetchSessions(), fetchStats()]); };
    const saveEdit = async (event) => {
        event.preventDefault();
        if (!editing || busy) return;
        setBusy(true);
        setActionError("");
        try {
            await updateInventorySession(editing.id, inventoryType, `${inventoryDate}T12:00:00`);
            if (beforeFile && afterFile) await replaceInventorySessionExcel(editing.id, beforeFile, afterFile);
            setEditing(null);
            setActionMessage(t.sessionActionSuccess);
            await refresh();
        } catch (error) {
            setActionError(error?.message || t.sessionActionFailed);
        } finally { setBusy(false); }
    };
    const removeSession = async (session) => {
        if (busy || !window.confirm(t.confirmDeleteSession)) return;
        setBusy(true);
        setActionError("");
        try {
            await deleteInventorySession(session.id);
            await refresh();
            setActionMessage(t.sessionActionSuccess);
        } catch (error) {
            setActionError(error?.message || t.sessionActionFailed);
        } finally { setBusy(false); }
    };
    return (
        <main
            className={styles.page}
            dir={direction}
        >
            <SessionHeader />
            {actionError && !editing && <p role="alert">{actionError}</p>}
            {actionMessage && <p role="status">{actionMessage}</p>}
            {editing && (
                <div className={styles.modalOverlay} onMouseDown={e => { if (e.target === e.currentTarget && !busy) setEditing(null); }}>
                    <section className={styles.modalDialog} role="dialog" aria-modal="true" aria-labelledby="edit-session-title" dir={direction}>
                        <form onSubmit={saveEdit} className={styles.editPanel}>
                            <div className={styles.modalHeader}>
                                <h3 id="edit-session-title">{t.editSession} — {editing.sessionNumber}</h3>
                                <button type="button" className={styles.modalClose} onClick={() => setEditing(null)} disabled={busy} aria-label={t.cancelAction}>×</button>
                            </div>
                            {actionError && <p role="alert" className={styles.modalError}>{actionError}</p>}
                            <div className={styles.modalFields}>
                                <label>{t.inventoryType}<select value={inventoryType} onChange={e => setInventoryType(e.target.value)} required><option value="1">{t.semiAnnual}</option><option value="2">{t.annual}</option></select></label>
                                <label>{t.date}<input type="date" value={inventoryDate} onChange={e => setInventoryDate(e.target.value)} required /></label>
                            </div>
                            <h4>{t.replaceExcel}</h4>
                            <div className={styles.modalFields}>
                                <label>{t.beforeFile}<input type="file" accept=".xlsx" onChange={e => setBeforeFile(e.target.files?.[0] || null)} /></label>
                                <label>{t.afterFile}<input type="file" accept=".xlsx" onChange={e => setAfterFile(e.target.files?.[0] || null)} /></label>
                            </div>
                            <div className={styles.modalActions}>
                                <button type="button" className={styles.cancelButton} disabled={busy} onClick={() => setEditing(null)}>{t.cancelAction}</button>
                                <button type="submit" className={styles.saveButton} disabled={busy || Boolean(beforeFile) !== Boolean(afterFile)}>{t.saveChanges}</button>
                            </div>
                        </form>
                    </section>
                </div>
            )}
            <SessionStats
                totalSessions={stats.total}
                activeSessions={stats.active}
                completedSessions={stats.completed}
                loading={loadingStats}
            />
            <SessionFilters
                filters={filters}
                onFiltersChange={
                    handleFiltersChange
                }
                branches={branches}
                stores={stores}
            />
            {masterDataError && (
                <div className={styles.masterDataError}>
                    <ErrorState
                        message={masterDataError}
                        onRetry={fetchMasterData}
                    />
                </div>
            )}
            <section
                className={styles.sessionsSection}
            >
                <SessionsTable
                    sessions={sessions}
                    loading={loadingSessions}
                    error={sessionsError}
                    onRetry={fetchSessions}
                    onEdit={openEdit}
                    onDelete={removeSession}
                    canEdit={canEdit}
                    canDelete={canDelete}
                />
                {!loadingSessions &&
                    !sessionsError &&
                    totalItems > 0 && (
                        <Pagination
                            currentPage={page}
                            totalPages={totalPages}
                            pageSize={pageSize}
                            totalItems={totalItems}
                            onPageChange={setPage}
                            onPageSizeChange={
                                handlePageSizeChange
                            }
                        />
                    )}
            </section>
        </main>
    );
}

export default InventorySessions;