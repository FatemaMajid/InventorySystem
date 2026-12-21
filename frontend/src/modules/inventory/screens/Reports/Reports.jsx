import { scheduleRequest } from "../../../../services/scheduleRequest.js";
import WarehousePicker from "../../../../components/UI/BranchMultiSelect/WarehousePicker";
import BranchMultiSelect from "../../../../components/UI/BranchMultiSelect/BranchMultiSelect";
import { consolidatedScope } from "../../services/consolidatedScope";
import InventoryDataNotice from "../../../../components/UI/InventoryDataNotice/InventoryDataNotice";
import { useLocation, useNavigate } from "react-router-dom";
import { reportEntry } from "../../services/reportNavigation";
import { realBranches } from "../../../../services/locationOptions";
import TotalsCard from "../../components/Dashboard/TotalsCard/TotalsCard.jsx";
import { getBranches } from "../../../../services/branchService";
import { getStores } from "../../../../services/storeService";
import { hasPermission } from "../../../../services/permissionService";
import { comparisonSort } from "../../services/comparisonSort";
import { useCallback, useEffect, useRef, useState } from "react";

import { useLanguage } from "../../../../context/useLanguage";
import { useInventorySession } from "../../../../context/useInventorySession";

import { getInventoryDashboard, getInventoryComparison, getConsolidatedOverview } from "../../services/dashboardService";
import { exportReport } from "../../services/reportService";

import ReportHeader from "../../components/Reports/ReportHeader/ReportHeader";
import ReportSession from "../../components/Reports/ReportSession/ReportSession";
import ReportSummary from "../../components/Reports/ReportSummary/ReportSummary";
import ReportOverview from "../../components/Reports/ReportOverview/ReportOverview";
import ReportActions from "../../components/Reports/ReportActions/ReportActions";
import ReportTabs from "../../components/Reports/ReportTabs/ReportTabs";

import ComparisonFilters from "../../components/ComparisonResults/ComparisonFilters/ComparisonFilters";
import { ReportPotentialMatches } from "../../components/Dashboard/PotentialMatches/PotentialMatches";
import ComparisonTable from "../../components/ComparisonResults/ComparisonTable/ComparisonTable";
import Pagination from "../../components/Dashboard/ComparisonResults/Pagination";
import LoadingState from "../../../../components/UI/Loading/LoadingState/LoadingState";
import ErrorState from "../../../../components/UI/ErrorState/ErrorState";

import styles from "./Reports.module.css";

const DEFAULT_PAGE_SIZE = 20;
const EMPTY_FILTERS = { search: "", status: "All", unit: "All", merchandiseType: "All", reviewOnly: false, quantitySort: "default", sortField: "default", sortDirection: "desc", categoryId: "", catalogSelection: "" };

function SingleReport({entry}) {
  const { translations, language, direction } = useLanguage();
  const { activeSession } = useInventorySession();

  const t = translations.reports;
  const sessionId = entry.sessionId || activeSession?.id;

  const [activeTab, setActiveTab] = useState(entry.tab);
  const [dashboard, setDashboard] = useState(null);
  const [comparison, setComparison] = useState([]);
  const [pairs, setPairs] = useState([]);
  const [filteredTotals,setFilteredTotals]=useState(null);
  const [availableUnits, setAvailableUnits] = useState([]);
  const [hasItemsWithoutUnit, setHasItemsWithoutUnit] = useState(false);
  const [totalItems, setTotalItems] = useState(0);
  const [filters, setFilters] = useState(() => ({...EMPTY_FILTERS,status:entry.status,unit:entry.unit}));
  const [currentPage, setCurrentPage] = useState(1);
  const [pageSize, setPageSize] = useState(DEFAULT_PAGE_SIZE);
  const [loadingDashboard, setLoadingDashboard] = useState(false);
  const [loadingComparison, setLoadingComparison] = useState(false);
  const [exporting, setExporting] = useState(false);
  const [error, setError] = useState("");
  const [comparisonError, setComparisonError] = useState("");

  const loadDashboard = useCallback(async () => {
    if (!sessionId) {
      setDashboard(null);
      return;
    }

    setLoadingDashboard(true);
    setError("");

    try {
      const response = await getInventoryDashboard(sessionId);
      setDashboard(response?.data ?? response);
    } catch (err) {
      setDashboard(null);
      setError(err?.message || t.error);
    } finally {
      setLoadingDashboard(false);
    }
  }, [sessionId, t.error]);

  const comparisonRequest = useRef(0);
  const loadComparison = useCallback(async () => {
    const requestId = ++comparisonRequest.current;
    if (!sessionId) {
      setComparison([]);
      setPairs([]);
      setAvailableUnits([]);
      setHasItemsWithoutUnit(false);
      setTotalItems(0);
      return;
    }

    setFilteredTotals(null);
    setLoadingComparison(true);
    setComparisonError("");

    try {
      const response = await getInventoryComparison({
        sessionId,
        pairView: filters.status === "Offsetting",
        pageNumber: currentPage,
        pageSize,
        itemCode: filters.search,
        itemName: filters.search,
        unitId: filters.unit === "All" || filters.unit === "WithoutUnit" ? null : filters.unit,
        withoutUnit: filters.unit === "WithoutUnit",
        merchandiseType: filters.merchandiseType,
        categoryId: filters.categoryId || null,
        catalogSelection: filters.catalogSelection,
        reviewOnly: filters.reviewOnly,
        status: filters.status === "All" ? "" : filters.status,
        ...comparisonSort(filters),
      });

      if (requestId !== comparisonRequest.current) return;
      const data = response?.data ?? response;
      setComparison(data?.items ?? []);
      setPairs(data?.pairs ?? []);
      setFilteredTotals(data?.filteredTotals??null);
      setAvailableUnits(data?.availableUnits ?? []);
      setHasItemsWithoutUnit(Boolean(data?.hasItemsWithoutUnit));
      setTotalItems(Number(data?.totalCount ?? 0));
    } catch (err) {
      if (requestId !== comparisonRequest.current) return;
      setComparison([]);
      setPairs([]);
      setTotalItems(0);
      setComparisonError(err?.message || t.error);
    } finally {
      if (requestId === comparisonRequest.current) setLoadingComparison(false);
    }
  }, [sessionId, currentPage, pageSize, filters, t.error]);

  useEffect(() => {
    return scheduleRequest(loadDashboard);
  }, [loadDashboard]);

  useEffect(() => {
    if (activeTab === "comparison") {
      return scheduleRequest(loadComparison);
    }
  }, [activeTab, loadComparison]);


  const handleFilterChange = (field, value) => {
    setFilters((current) => ({ ...current, [field]: value }));
    setCurrentPage(1);
  };

  const handleClearFilters = () => {
    setFilters(EMPTY_FILTERS);
    setCurrentPage(1);
  };

  const handleExport = async (format) => {
    if (!sessionId || exporting) return;

    setExporting(true);
    setError("");

    try {
      await exportReport(sessionId, format, language, activeTab === "comparison" ? filters : EMPTY_FILTERS);
    } catch (err) {
      setError(err?.message || t.exportError);
    } finally {
      setExporting(false);
    }
  };

  if (!sessionId) {
    return (
      <main className={styles.page} dir={direction}>
        <ReportHeader />
        <div className={styles.emptySession}>
          {t.noActiveSession}
        </div>
      </main>
    );
  }

  const totalPages = Math.max(1, Math.ceil(totalItems / pageSize));

  return (
    <main className={styles.page} dir={direction}>
      <div className={styles.topRow}>
        <ReportHeader />
        <ReportActions
          loading={exporting || (activeTab === "comparison" && loadingComparison)}
          onExport={handleExport}
          filteredComparison={activeTab === "comparison"}
        />
      </div>

      <ReportSession data={dashboard} />
      {!loadingDashboard && <InventoryDataNotice state={dashboard?.session?.dataState}/> }

      <ReportSummary data={dashboard} loading={loadingDashboard} />

      {error && !loadingDashboard && (
        <div className={styles.error}>
          <ErrorState message={error} onRetry={loadDashboard} />
        </div>
      )}

      <ReportTabs activeTab={activeTab} onChange={setActiveTab} />

      {activeTab === "overview" ? (
        <ReportOverview data={dashboard} loading={loadingDashboard} onStatusSelect={status=>{setFilters({...EMPTY_FILTERS,status:status==="Match"?"NoDifference":status==="NewlyCounted"?"AfterOnly":status==="UnitNotDefined"?"All":status,unit:status==="UnitNotDefined"?"WithoutUnit":"All"});setCurrentPage(1);setActiveTab("comparison");}} />
      ) : (
        <section className={styles.comparisonSection}>
          <ComparisonFilters
            showQuantitySort
            filters={filters}
            units={availableUnits}
            hasItemsWithoutUnit={hasItemsWithoutUnit || filters.unit === "WithoutUnit"}
            onChange={handleFilterChange}
            onClear={handleClearFilters}
          />

          {!loadingComparison && !comparisonError && filteredTotals && <TotalsCard title={translations.consolidatedDashboard.total} data={filteredTotals} t={translations.consolidatedDashboard} status={filters.status}/>}
          {filters.status === "Offsetting" ? <ReportPotentialMatches rows={pairs} total={totalItems} loading={loadingComparison} error={comparisonError}/> : <ComparisonTable
            items={comparison}
            loading={loadingComparison}
            error={comparisonError}
            onRetry={loadComparison}
            page={currentPage}
            pageSize={pageSize}
          />}

          {!loadingComparison && !comparisonError && totalItems > 0 && (
            <Pagination
              page={currentPage}
              totalPages={totalPages}
              pageSize={pageSize}
              totalItems={totalItems}
              onPageChange={setCurrentPage}
              pageSizeOptions={[10, 20, 50, 100]}
              pageSizeLabel={translations.pagination.rowsPerPage}
              onPageSizeChange={(size) => {
                setPageSize(Number(size));
                setCurrentPage(1);
              }}
            />
          )}
        </section>
      )}
    </main>
  );
}

function ConsolidatedReport({entry}){
  const {translations,language,direction}=useLanguage();
  const t=translations.consolidatedDashboard;
  const [year,setYear]=useState(entry.year);
  const [type,setType]=useState(entry.type);
  const [branch,setBranch]=useState(entry.branch);
  const [store,setStore]=useState(entry.store);
  const [locations,setLocations]=useState({branches:[],stores:[]});
  const [locationError,setLocationError]=useState(false);
  const [filters,setFilters]=useState(()=>({...EMPTY_FILTERS,status:entry.status,unit:entry.unit}));
  const [page,setPage]=useState(1);
  const [pageSize,setPageSize]=useState(DEFAULT_PAGE_SIZE);
  const [result,setResult]=useState(null);
  const [loading,setLoading]=useState(true);
  const [error,setError]=useState("");
  const [exporting,setExporting]=useState(false);
  const [exportError,setExportError]=useState("");
  const [revision,setRevision]=useState(0);
  const [activeTab,setActiveTab]=useState(entry.tab);
  const [overview,setOverview]=useState(null);
  const [overviewLoading,setOverviewLoading]=useState(true);
  const [overviewError,setOverviewError]=useState("");
  const scope=consolidatedScope(year,type,branch,store);
  useEffect(()=>{if(activeTab!=="overview")return;let live=true;setOverview(null);setOverviewLoading(true);setOverviewError("");getConsolidatedOverview(consolidatedScope(year,type,branch,store)).then(r=>{if(live)setOverview(r?.data??r);}).catch(e=>{if(live)setOverviewError(e?.message||t.error);}).finally(()=>{if(live)setOverviewLoading(false);});return()=>{live=false;};},[activeTab,year,type,branch,store,revision,t.error]);
  const overviewData=overview ? {categoryTotals:overview.categories, summary:{totalItems:overview.totals.count,match:overview.categories.match.count}, attention:overview.attention, statuses:[["increase","Increase"],["decrease","Decrease"],["match","Match"],["newlyCounted","NewlyCounted"],["fullyDepleted","FullyDepleted"]].map(([key,status])=>({status,count:overview.categories[key].count})), inventoryQuantity:{totalQuantityBefore:overview.totals.quantityBefore,totalQuantityAfter:overview.totals.quantityAfter}, financial:{totalValueBefore:overview.totals.valueBefore,totalValueAfter:overview.totals.valueAfter}, topValueDifferences:overview.topValueDifferences, offsettingPairCount:overview.offsettingPairCount} : null;
  useEffect(()=>{let live=true;Promise.all([getBranches(),getStores()]).then(([b,s])=>{if(live)setLocations({branches:Array.isArray(b?.data??b)?(b?.data??b):[],stores:Array.isArray(s?.data??s)?(s?.data??s):[]});}).catch(()=>{if(live)setLocationError(true);});return()=>{live=false;};},[]);
  useEffect(()=>{if(activeTab!=="comparison")return;let live=true;setResult(null);setLoading(true);setError("");getInventoryComparison({scope:consolidatedScope(year,type,branch,store),language,pairView:filters.status==="Offsetting",pageNumber:page,pageSize,itemCode:filters.search,itemName:filters.search,unitId:filters.unit==="All"||filters.unit==="WithoutUnit"?null:filters.unit,withoutUnit:filters.unit==="WithoutUnit",merchandiseType:filters.merchandiseType,categoryId:filters.categoryId||null,catalogSelection:filters.catalogSelection,reviewOnly:filters.reviewOnly,status:filters.status==="All"?"":filters.status,...comparisonSort(filters)}).then(r=>{if(live)setResult(r?.data??r);}).catch(e=>{if(live)setError(e?.message||t.error);}).finally(()=>{if(live)setLoading(false);});return()=>{live=false;};},[activeTab,year,type,branch,store,language,page,pageSize,filters,revision,t.error]);
  const changeScope=(setter,value)=>{setter(value);setPage(1);setFilters(EMPTY_FILTERS);setResult(null);setOverview(null);setLoading(true);setOverviewLoading(true);setExportError("");};
  const name=(x,p)=> (language==="en"?x[`${p}NameEnglish`]:x[`${p}NameArabic`])||x[`${p}NameArabic`]||x[`${p}NameEnglish`]||String(x.id);
  const branchOptions=realBranches(locations.branches).sort((a,b)=>String(a.branchCode).localeCompare(String(b.branchCode),"en",{numeric:true}));
  const years=Array.from(new Set([year,...Array.from({length:15},(_,i)=>String(new Date().getFullYear()-i))])).sort((a,b)=>Number(b)-Number(a));
  const select=(label,value,onChange,options)=><label>{label}<select value={value} onChange={e=>onChange(e.target.value)}>{options.map(([v,l])=><option key={v} value={v}>{l}</option>)}</select></label>;
  const canExportResult = activeTab==="overview" ? !overviewLoading && !overviewError && overview?.sessionCount>0 : !error && !!result && (result.totalCount > 0 || (result.scopeSessionCount > 0 && filters.status === "All" && filters.unit === "All" && filters.merchandiseType === "All" && !filters.reviewOnly && !filters.search?.trim()));
  async function download(format){if(exporting||(activeTab==="comparison"&&loading)||!canExportResult)return;setExporting(true);setExportError("");try{await exportReport(null,format,language,activeTab==="overview"?EMPTY_FILTERS:filters,scope);}catch(e){setExportError(e?.message||t.exportError);}finally{setExporting(false);}}
  return <main className={styles.page} dir={direction}>
    <div className={styles.topRow}><ReportHeader/>{hasPermission("Comparison.Export")&&<ReportActions loading={exporting||(activeTab==="comparison"&&loading)||!canExportResult} onExport={download} recommendations filteredComparison={activeTab === "comparison"}/>}</div>
    <section className={styles.scopeFilters}>
      {select(t.year,year,v=>changeScope(setYear,v),years.map(y=>[y,y]))}
      {select(t.type,type,v=>changeScope(setType,v),[["2",t.annual],["1",t.semi]])}
      <BranchMultiSelect value={branch} onChange={v=>{setStore("");changeScope(setBranch,v);}} options={branchOptions.map(x=>[String(x.id),name(x,"branch")])}/>
      <WarehousePicker value={store} onChange={v=>changeScope(setStore,v)} branch={branch} locations={locations} name={name}/>
    </section>
    {(locationError||exportError)&&<p role="alert">{exportError||t.error}</p>}
    {activeTab==="overview" ? (!overviewLoading && !overviewError && <InventoryDataNotice sessions={overview?.sessions ?? []}/>) : (!loading && !error && <InventoryDataNotice sessions={result?.scopeDataStates ?? []}/>)}
    <ReportTabs activeTab={activeTab} onChange={setActiveTab}/>
    {activeTab==="overview" ? (overviewLoading ? <LoadingState/> : overviewError ? <ErrorState message={overviewError} onRetry={()=>setRevision(n=>n+1)}/> : !overview?.sessionCount ? <p className={styles.emptySession}>{t.empty}</p> : <><ReportSummary data={overviewData}/><ReportOverview data={overviewData} onStatusSelect={status=>{setFilters({...EMPTY_FILTERS,status:status==="Match"?"NoDifference":status==="NewlyCounted"?"AfterOnly":status==="UnitNotDefined"?"All":status,unit:status==="UnitNotDefined"?"WithoutUnit":"All"});setPage(1);setActiveTab("comparison");}}/></>) : <section className={styles.comparisonSection}>
      <ComparisonFilters showQuantitySort filters={filters} units={result?.availableUnits??[]} hasItemsWithoutUnit={Boolean(result?.hasItemsWithoutUnit) || filters.unit === "WithoutUnit"} onChange={(field,value)=>{setFilters(old=>({...old,[field]:value}));setPage(1);}} onClear={()=>{setFilters(EMPTY_FILTERS);setPage(1);}}/>
      {!loading&&!error&&result?.filteredTotals&&<TotalsCard data={result.filteredTotals} t={t} status={filters.status}/>}
      {filters.status==="Offsetting" ? <ReportPotentialMatches showLocation rows={result?.pairs??[]} total={result?.totalCount??0} loading={loading} error={error}/> : <ComparisonTable showLocation items={result?.items??[]} loading={loading} error={error} onRetry={()=>setRevision(n=>n+1)} page={page} pageSize={pageSize}/>}
      {!loading&&!error&&result?.totalCount>0&&<Pagination page={page} totalPages={Math.max(1,Math.ceil(result.totalCount/pageSize))} pageSize={pageSize} totalItems={result.totalCount} onPageChange={setPage} pageSizeOptions={[10,20,50,100]} pageSizeLabel={translations.pagination.rowsPerPage} onPageSizeChange={size=>{setPageSize(Number(size));setPage(1);}}/>}
    </section>}
  </main>;
}

function Reports(){
  const {translations,language}=useLanguage();
  const location=useLocation();
  const navigate=useNavigate();
  const {activeSession}=useInventorySession();
  const entry=reportEntry(location.search);
  const mode=entry.mode;
  const key=location.search+":"+(entry.sessionId || activeSession?.id || "");
  const setMode=value=>navigate(value==="combined"?"/reports?mode=combined":"/reports");
  const t=translations.consolidatedDashboard;
  if (entry.invalidWarehouseScope) {
    return (
      <main role="alert">
        <p>{language === "ar" ? "رابط المستودع قديم أو غير صالح. اختاري المستودعات الفعلية من جديد." : "The warehouse link is obsolete or invalid. Select the actual warehouses again."}</p>
        <button type="button" onClick={() => navigate("/reports?mode=combined", { replace: true })}>
          {language === "ar" ? "اختيار نطاق جديد" : "Choose a new scope"}
        </button>
      </main>
    );
  }
  if(!hasPermission("Comparison.View")) return <SingleReport key={key} entry={entry}/>;
  return <><div className={styles.reportMode}><button type="button" aria-pressed={mode==="single"} onClick={()=>setMode("single")}>{t.individual}</button><button type="button" aria-pressed={mode==="combined"} onClick={()=>setMode("combined")}>{t.consolidated}</button></div>{mode==="single"?<SingleReport key={key} entry={entry}/>:<ConsolidatedReport key={location.search} entry={entry}/>}</>;
}
export default Reports;
