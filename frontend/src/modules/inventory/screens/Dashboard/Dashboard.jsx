import { scheduleRequest } from "../../../../services/scheduleRequest.js";
import InventoryRecommendations from "../../components/Dashboard/InventoryRecommendations/InventoryRecommendations";
import InventoryDataNotice from "../../../../components/UI/InventoryDataNotice/InventoryDataNotice";
import ConsolidatedDashboard from "../../components/Dashboard/ConsolidatedDashboard/ConsolidatedDashboard";
import { useCallback, useEffect, useState } from "react";
import { reportLink } from "../../services/reportNavigation";
import { hasPermission } from "../../../../services/permissionService";
import { useNavigate } from "react-router-dom";
import { useLanguage } from "../../../../context/useLanguage";
import { useInventorySession } from "../../../../context/useInventorySession";
import DashboardHeader from "../../components/Dashboard/DashboardHeader/DashboardHeader";
import KpiCard from "../../components/Dashboard/KpiCard/KpiCard";
import FinancialSummary from "../../components/Dashboard/FinancialSummary/FinancialSummary";
import StatusChart from "../../components/Dashboard/StatusChart/StatusChart";
import ValueChart from "../../components/Dashboard/ValueChart/ValueChart";
import TopDifferences from "../../components/Dashboard/TopDifferences/TopDifferences";
import AttentionSummary from "../../components/Dashboard/AttentionSummary/AttentionSummary";
import ComparisonResults from "../../components/Dashboard/ComparisonResults/ComparisonResults";
import PotentialMatches from "../../components/Dashboard/PotentialMatches/PotentialMatches";
import LoadingState from "../../../../components/UI/Loading/LoadingState/LoadingState";
import ErrorState from "../../../../components/UI/ErrorState/ErrorState";
import Icon from "../../../../components/UI/Icon/Icon";
import InventoryQuantitySummary from "../../components/Dashboard/InventoryQuantitySummary/InventoryQuantitySummary";
import {
    getInventoryDashboard,
    exportDashboardExcel,
    exportDashboardPdf,
} from "../../services/dashboardService";
import { getBranches } from "../../../../services/branchService";
import { getStores } from "../../../../services/storeService";
import styles from "./Dashboard.module.css";

function SingleDashboard() {
    const navigate = useNavigate();
    const { translations, language } = useLanguage();
    const { activeSession } = useInventorySession();
    const sessionId = activeSession?.id;
    const t = translations.dashboard;
    const [dashboardData, setDashboardData] = useState(null);
    const [loading, setLoading] = useState(true);
    const [error, setError] = useState("");
    const [exporting, setExporting] = useState("");
    const [comparisonTab,setComparisonTab] = useState("comparison");
    const [locations, setLocations] = useState({ branches: [], stores: [] });

    useEffect(() => {
        let cancelled = false;
        async function loadLocations() {
            const [branchesResult, storesResult] = await Promise.allSettled([
                getBranches(),
                getStores()
            ]);
            if (cancelled) return;
            const branchesResponse = branchesResult.status === "fulfilled"
                ? branchesResult.value : [];
            const storesResponse = storesResult.status === "fulfilled"
                ? storesResult.value : [];
            const branches = branchesResponse?.data ?? branchesResponse;
            const stores = storesResponse?.data ?? storesResponse;
            setLocations({
                branches: Array.isArray(branches) ? branches : [],
                stores: Array.isArray(stores) ? stores : []
            });
        }
        loadLocations();
        return () => { cancelled = true; };
    }, []);


    const loadDashboard = useCallback(async () => {
        if (!sessionId) {
            setDashboardData(null);
            setLoading(false);
            setError("");
            return;
        }

        try {
            setLoading(true);
            setError("");
            const response = await getInventoryDashboard(sessionId);
            setDashboardData(response?.data ?? response);
        } catch (err) {
            console.error("Failed to load dashboard:", err);
            setDashboardData(null);
            setError(
                err?.message ||
                t.errors?.loadDashboard ||
                translations.common.error
            );
        } finally {
            setLoading(false);
        }
    }, [sessionId, t.errors, translations.common.error]);

    useEffect(() => {
        return scheduleRequest(loadDashboard);
    }, [loadDashboard]);

    const handleExportExcel = async () => {
        if (!sessionId || exporting) return;

        try {
            setExporting("excel");

            await exportDashboardExcel(
                sessionId,
                language
            );
        } catch (err) {
            console.error("Failed to export Excel:", err);
            setError(
                err?.message ||
                t.errors?.exportExcel ||
                translations.common.error
            );
        } finally {
            setExporting("");
        }
    };

    const handleExportPdf = async (format = "pdf") => {
        if (!sessionId || exporting) return;

        try {
            setExporting(format);

            await exportDashboardPdf(sessionId, language, format);
        } catch (err) {
            console.error("Failed to export PDF:", err);
            setError(
                err?.message ||
                t.errors?.exportPdf ||
                translations.common.error
            );
        } finally {
            setExporting("");
        }
    };

    const handleAttentionView = (attentionType = "All") => {
        const sourceSession = dashboardData?.session;
        if (!sourceSession?.sessionId) return;
        const params = new URLSearchParams({
            sessionId: String(sourceSession.sessionId),
            sessionNumber: sourceSession.sessionNumber,
            attentionType,
        });
        navigate(`/attention-items?${params.toString()}`);
    };

    if (loading) {
        return (
            <main className={styles.dashboard}>
                <LoadingState />
            </main>
        );
    }

    if (error) {
        return (
            <main className={styles.dashboard}>
                <ErrorState
                    message={error}
                    onRetry={loadDashboard}
                />
            </main>
        );
    }

    if (!dashboardData) {
        return (
            <main className={styles.dashboard}>
                <section className={styles.emptyState}>
                    <div className={styles.emptyStateIcon}>
                        <Icon name="inventory" size={30} />
                    </div>
                    <h1>{t.emptyState?.title}</h1>
                    <p>{t.emptyState?.description}</p>
                    <button
                        type="button"
                        className={styles.emptyStateButton}
                        onClick={() => navigate("/inventory-sessions")}
                    >
                        <Icon name="inventory" size={18} />
                        <span>{t.emptyState?.selectSession}</span>
                    </button>
                </section>
            </main>
        );
    }

    const {
        session,
        summary,
        inventoryQuantity,
        financial,
        statuses,
        topValueDifferences,
        attention,
    } = dashboardData;

    const selectedBranch = locations.branches.find(
        (branch) => String(branch.id) === String(session.branchId)
    );
    const selectedStore = locations.stores.find(
        (store) => String(store.id) === String(session.storeId)
    );
    const branchName = (language === "en"
        ? selectedBranch?.branchNameEnglish
        : selectedBranch?.branchNameArabic) || session.branchName;
    const storeName = (language === "en"
        ? selectedStore?.storeNameEnglish
        : selectedStore?.storeNameArabic) || session.storeName;

    const statusMap = Object.fromEntries(
        (statuses || []).map((item) => [
            item.status,
            item.count,
        ])
    );

    const cards = [
        {
            id: "total",
            key: "totalItems",
            value: summary.totalItems,
            icon: "totalItems",
            type: "total",
        },
        {
            id: "increase",
            key: "increase",
            value: summary.increase,
            icon: "increase",
            type: "increase",
        },
        {
            id: "decrease",
            key: "decrease",
            value: summary.decrease,
            icon: "decrease",
            type: "decrease",
        },
        {
            id: "match",
            key: "match",
            value: summary.match,
            icon: "tick",
            type: "match",
        },
        {
            id: "newly-counted",
            key: "newlyCounted",
            value: summary.newlyCounted,
            icon: "plus",
            type: "new",
        },
        {
            id: "fully-depleted",
            key: "fullyDepleted",
            value: summary.fullyDepleted,
            icon: "depleted",
            type: "depleted",
        },
        {
            id: "price-changed",
            key: "priceChanged",
            value: summary.priceChanged,
            icon: "priceChange",
            type: "price",
        },
        {
            id: "unit-not-defined",
            key: "unitNotDefined",
            value: summary.unitNotDefined,
            icon: "changeUnit",
            type: "unit",
        },
        {
            id: "quantity-before",
            key: "totalQuantityBefore",
            value: inventoryQuantity?.totalQuantityBefore,
            icon: "inventory",
            type: "total",
        },
        {
            id: "quantity-after",
            key: "totalQuantityAfter",
            value: inventoryQuantity?.totalQuantityAfter,
            icon: "inventory",
            type: "total",
        },
    ];

    return (
        <main className={styles.dashboard}>
            <DashboardHeader
                session={{
                    number: session.sessionNumber,
                    status: session.status,
                    type: session.inventoryType,
                    date: session.inventoryDate,
                    branch: branchName,
                    store: storeName,
                }}
                onExportExcel={handleExportExcel}
                onExportPdf={handleExportPdf}
                exporting={!!exporting}
            />

            <InventoryDataNotice state={session.dataState}/>
            <section className={styles.kpiSection}>
                <KpiCard
                    cards={cards}
                    loading={false}
                    onCardClick={hasPermission("Report.View") && hasPermission("Comparison.View") ? card => navigate(reportLink(card, { sessionId: session.sessionId })) : undefined}
                />
            </section>


            <section className={styles.inventoryQuantitySection}>
                <InventoryQuantitySummary
                    totalQuantityBefore={inventoryQuantity?.totalQuantityBefore}
                    totalQuantityAfter={inventoryQuantity?.totalQuantityAfter}
                    quantityDifference={inventoryQuantity?.quantityDifference}
                    quantityIncrease={inventoryQuantity?.quantityIncrease}
                    quantityDecrease={inventoryQuantity?.quantityDecrease}
                />
            </section>

            <section className={styles.financialSummarySection}>
                <FinancialSummary
                    totalValueBefore={financial.totalValueBefore}
                    totalValueAfter={financial.totalValueAfter}
                    totalDifference={financial.totalDifference}
                    differencePercentage={financial.differencePercentage}
                />
            </section>

            <section className={styles.chartSection}>
                <StatusChart
                    increase={
                        statusMap.Increase ??
                        summary.increase
                    }
                    decrease={
                        statusMap.Decrease ??
                        summary.decrease
                    }
                    match={
                        statusMap.Match ??
                        summary.match
                    }
                    newlyCounted={
                        statusMap.NewlyCounted ??
                        summary.newlyCounted
                    }
                    fullyDepleted={
                        statusMap.FullyDepleted ??
                        summary.fullyDepleted
                    }
                />

                <ValueChart
                    beforeValue={financial.totalValueBefore}
                    afterValue={financial.totalValueAfter}
                />

                <TopDifferences
                    items={topValueDifferences}
                />
            </section>

            <section className={styles.attentionSection}>
                <AttentionSummary
                    data={attention}
                    onViewAll={handleAttentionView}
                />
            </section>

            <section className={styles.ComparisonResults}>
                <div role="tablist" aria-label={t.potentialMatches.tabsLabel} className={styles.comparisonTabs}>
                    <button type="button" role="tab" aria-selected={comparisonTab === "comparison"} onClick={() => setComparisonTab("comparison")}>{t.comparisonResults.title}</button>
                    <button type="button" role="tab" aria-selected={comparisonTab === "matches"} onClick={() => setComparisonTab("matches")}>{t.potentialMatches.title}</button>
                    <button type="button" role="tab" aria-selected={comparisonTab === "doubled"} onClick={() => setComparisonTab("doubled")}>{translations.consolidatedDashboard.doubled}</button>
                </div>
                {comparisonTab === "comparison" ? <ComparisonResults key={`comparison-${session.sessionId}`} sessionId={session.sessionId} /> : comparisonTab === "doubled" ? <ComparisonResults key={`doubled-${session.sessionId}`} sessionId={session.sessionId} fixedStatus="Doubled" /> : <PotentialMatches key={session.sessionId} sessionId={session.sessionId} />}
            </section>
            <InventoryRecommendations key={session.sessionId} result={{analysis:dashboardData.analysis}}/>
        </main>
    );
}

function Dashboard() {
    const [mode, setMode] = useState("single");
    const { translations } = useLanguage();
    const t = translations.consolidatedDashboard;
    return <><div className={styles.modeSwitch} role="group" aria-label={t.consolidated}><button type="button" aria-pressed={mode === "single"} onClick={() => setMode("single")}>{t.individual}</button><button type="button" aria-pressed={mode === "combined"} onClick={() => setMode("combined")}>{t.consolidated}</button></div>{mode === "single" ? <SingleDashboard /> : <ConsolidatedDashboard />}</>;
}
export default Dashboard;


