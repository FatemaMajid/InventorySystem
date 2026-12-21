import { scheduleRequest } from "../../../../services/scheduleRequest.js";
import { useCallback, useEffect, useMemo, useRef, useState } from "react";
import { useSearchParams } from "react-router-dom";
import { useLanguage } from "../../../../context/useLanguage";
import { useInventorySession } from "../../../../context/useInventorySession";
import { getAttentionItems } from "../../services/attentionService";
import { getInventorySessions } from "../../services/inventorySessionService";
import AttentionHeader from "../../components/AttentionItems/AttentionHeader/AttentionHeader";
import AttentionSession from "../../components/AttentionItems/AttentionSession/AttentionSession";
import AttentionSummary from "../../components/AttentionItems/AttentionSummary/AttentionSummary";
import AttentionFilters from "../../components/AttentionItems/AttentionFilters/AttentionFilters";
import AttentionTable from "../../components/AttentionItems/AttentionTable/AttentionTable";
import Pagination from "../../components/Dashboard/ComparisonResults/Pagination";
import { ReportPotentialMatches } from "../../components/Dashboard/PotentialMatches/PotentialMatches";
import ErrorState from "../../../../components/UI/ErrorState/ErrorState";
import styles from "./AttentionItems.module.css";

const ATTENTION_TYPES = [
    "NewlyCounted",
    "FullyDepleted",
    "UnitNotDefined",
    "PriceChanged",
    "Doubled",
    "Offsetting",
];

function AttentionItems() {
    const [searchParams, setSearchParams] = useSearchParams();
    const [pageSize, setPageSize] = useState(20);

    const { direction, translations } = useLanguage();
    const { activeSession, setActiveSession } = useInventorySession();

    const t = translations.attentionItems;
    const activeSessionId = activeSession?.id;
    const activeSessionNumber = activeSession?.sessionNumber;

    const rawType = searchParams.get("attentionType") || "";
    const selectedAttentionType = ATTENTION_TYPES.find(type => type.toLowerCase() === rawType.toLowerCase()) || "All";
    const rawSessionId = searchParams.get("sessionId");
    const requestedSessionId = Number(rawSessionId);
    const requestedSessionNumber = searchParams.get("sessionNumber") || "";
    const hasRequestedSession = rawSessionId !== null;
    const [sessions, setSessions] = useState([]);
    const [fallbackSessionId, setFallbackSessionId] = useState(activeSession?.id ?? "");
    const [itemCode, setItemCode] = useState("");
    const [merchandiseType, setMerchandiseType] = useState("All");
    const [reviewOnly, setReviewOnly] = useState(false);
    const selectedSessionId = hasRequestedSession ? requestedSessionId : fallbackSessionId;
    const appliedFilters = useMemo(() => ({ itemCode, merchandiseType, reviewOnly, attentionType: selectedAttentionType }), [itemCode, merchandiseType, reviewOnly, selectedAttentionType]);
    const filters = appliedFilters;
    const sessionsRequestRef = useRef(0);

    const [summary, setSummary] = useState(null);
    const [items, setItems] = useState([]);
    const [pairs,setPairs] = useState([]);
    const requestRef = useRef(0);
    const [totalItems, setTotalItems] = useState(0);
    const [page, setPage] = useState(1);

    const [loadingSessions, setLoadingSessions] = useState(true);
    const [loadingItems, setLoadingItems] = useState(false);
    const [sessionsError, setSessionsError] = useState("");
    const [itemsError, setItemsError] = useState("");

    const selectedSession = useMemo(
        () => sessions.find(session => Number(session.id) === Number(selectedSessionId)) || null,
        [sessions, selectedSessionId]
    );

    const totalPages = Math.max(
        1,
        Math.ceil(totalItems / pageSize)
    );

    const loadSessions = useCallback(async () => {
        const requestId = ++sessionsRequestRef.current;
        setLoadingSessions(true);
        setSessionsError("");
        try {
            const response = await getInventorySessions({
                pageNumber: 1, pageSize: 300, sortBy: "InventoryDate", descending: true,
            });
            let list = (response?.data ?? response)?.items ?? [];
            if (requestId !== sessionsRequestRef.current) return;
            const wantedId = hasRequestedSession ? requestedSessionId : Number(activeSessionId);
            const wantedNumber = hasRequestedSession ? requestedSessionNumber : activeSessionNumber;
            let preferred = list.find(session => Number(session.id) === wantedId);
            // Older sessions may not be in the most recent 300. Search by session number, then verify ID.
            if (!preferred && Number.isSafeInteger(wantedId) && wantedId > 0 && wantedNumber) {
                const lookup = await getInventorySessions({ pageNumber: 1, pageSize: 300, sessionNumber: wantedNumber });
                if (requestId !== sessionsRequestRef.current) return;
                preferred = ((lookup?.data ?? lookup)?.items ?? []).find(session => Number(session.id) === wantedId);
                if (preferred) list = [preferred, ...list];
            }
            setSessions(list);
            if (hasRequestedSession && !preferred) {
                setSessionsError(t.sessionNotFound);
                return;
            }
            preferred ||= list[0];
            setFallbackSessionId(preferred?.id ?? "");
            if (preferred && Number(activeSessionId) !== Number(preferred.id)) setActiveSession(preferred);
        } catch {
            if (requestId !== sessionsRequestRef.current) return;
            setSessions([]);
            setFallbackSessionId("");
            setSessionsError(t.error);
        } finally {
            if (requestId === sessionsRequestRef.current) setLoadingSessions(false);
        }
    }, [hasRequestedSession, requestedSessionId, requestedSessionNumber, activeSessionId, activeSessionNumber, setActiveSession, t.error, t.sessionNotFound]);

    const loadItems = useCallback(
        async (sessionId, currentPage, currentFilters) => {
            const requestId=++requestRef.current;
            if (!sessionId) {
                setItems([]);
                setPairs([]);
                setSummary(null);
                setTotalItems(0);
                setLoadingItems(false);
                return;
            }

            setLoadingItems(true);
            setItemsError("");

            try {
                const response = await getAttentionItems({
                    sessionId,
                    pageNumber: currentPage,
                    pageSize,
                    itemCode: currentFilters.itemCode,
                    attentionType: currentFilters.attentionType,
                    merchandiseType: currentFilters.merchandiseType,
                    reviewOnly: currentFilters.reviewOnly,
                });

                if(requestId!==requestRef.current)return;
                const data=response?.data ?? response;
                setItems(data?.items ?? []);
                setPairs(data?.pairs ?? []);
                setSummary(data?.summary ?? null);
                setTotalItems(data?.totalCount ?? 0);
            } catch {
                if(requestId!==requestRef.current)return;
                setSummary(null);
                setPairs([]);
                setItems([]);
                setTotalItems(0);
                setItemsError(t.error);
            } finally {
                if(requestId===requestRef.current)setLoadingItems(false);
            }
        },
        [pageSize, t.error]
    );

    const invalidateSessions = useCallback(() => { sessionsRequestRef.current++; }, []);
    const invalidateItems = useCallback(() => { requestRef.current++; }, []);

    useEffect(() => {
        const cancel = scheduleRequest(loadSessions);
        return () => { cancel(); invalidateSessions(); };
    }, [loadSessions, invalidateSessions]);

    const [previousSessionId, setPreviousSessionId] = useState(selectedSessionId);
    const [previousAttentionType, setPreviousAttentionType] = useState(selectedAttentionType);
    if (previousSessionId !== selectedSessionId) {
        setPreviousSessionId(selectedSessionId);
        setPage(1);
        setItemCode("");
        setSummary(null);
    }
    if (previousAttentionType !== selectedAttentionType) {
        setPreviousAttentionType(selectedAttentionType);
        setPage(1);
    }

    useEffect(() => {
        if (loadingSessions) return;
        const cancel = scheduleRequest(() => loadItems(selectedSession ? Number(selectedSession.id) : 0, page, appliedFilters));
        return () => { cancel(); invalidateItems(); };
    }, [loadingSessions, selectedSession, page, appliedFilters, loadItems, invalidateItems]);

    const handleSessionChange = (sessionId) => {
        const session = sessions.find(item => Number(item.id) === Number(sessionId));
        if (!session) return;
        const params = new URLSearchParams(searchParams);
        params.set("sessionId", String(session.id));
        params.set("sessionNumber", session.sessionNumber);
        setPage(1);
        setItemCode("");
        setSummary(null);
        setSearchParams(params);
    };

    const handleFilterChange = (key, value) => {
        setPage(1);
        if (key === "attentionType") {
            const params = new URLSearchParams(searchParams);
            params.set("attentionType", value);
            setSearchParams(params);
        } else if (key === "merchandiseType") {
            setMerchandiseType(value);
        } else if (key === "reviewOnly") {
            setReviewOnly(value);
        } else if (key === "itemCode") {
            setItemCode(value);
        }
    };

    const handleClear = () => {
        setMerchandiseType("All");
        setReviewOnly(false);
        setItemCode("");
        setItemsError("");
        handleFilterChange("attentionType", "All");
    };

    return (
        <main className={styles.page} dir={direction}>
            <AttentionHeader />

            <AttentionSession
                sessions={sessions}
                selectedSessionId={selectedSession?.id ?? ""}
                onChange={handleSessionChange}
                loading={loadingSessions}
                session={selectedSession}
            />

            <AttentionSummary
                data={summary}
                loading={loadingSessions || (loadingItems && !summary)}
                selectedType={appliedFilters.attentionType}
                onSelect={value=>handleFilterChange("attentionType",value)}
            />

            <AttentionFilters
                filters={filters}
                onChange={handleFilterChange}
                onClear={handleClear}
            />

            {sessionsError && !loadingSessions && (
                <div className={styles.error}>
                    <ErrorState
                        message={sessionsError}
                        onRetry={loadSessions}
                    />
                </div>
            )}

            {appliedFilters.attentionType === "Offsetting" ? <ReportPotentialMatches rows={pairs} total={totalItems} loading={loadingSessions || loadingItems} error={itemsError}/> : <AttentionTable
                items={items}
                total={totalItems}
                selectedType={appliedFilters.attentionType}
                loading={loadingSessions || loadingItems}
                error={itemsError}
                onRetry={() =>
                    selectedSession &&
                    loadItems(
                        Number(selectedSessionId),
                        page,
                        appliedFilters
                    )
                }
            />}

            {!loadingSessions && !loadingItems &&
                !itemsError &&
                totalItems > 0 && (
                    <Pagination
                        page={page}
                        pageSizeOptions={[10,20,50,100]}
                        pageSizeLabel={translations.pagination.rowsPerPage}
                        totalPages={totalPages}
                        pageSize={pageSize}
                        totalItems={totalItems}
                        onPageChange={setPage}
                        onPageSizeChange={(size) => {
                            setPageSize(Number(size));
                            setPage(1);
                        }}
                    />
                )}
        </main>
    );
}

export default AttentionItems;
