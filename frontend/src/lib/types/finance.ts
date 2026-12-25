export type PocketType = 'Cash' | 'Bank' | 'DigitalWallet' | 'Savings' | 'Other';
export type TaxRateScope = 'Sales' | 'Purchase' | 'Both';
export type TaxCalculationMode = 'Exclusive' | 'Inclusive';
export type PaperFormat = 'Thermal58mm' | 'Thermal80mm' | 'A5' | 'A4';
export type DistributionBaseMode = 'CashBasis' | 'AccrualOperatingProfit' | 'ManualBase';

export interface TaxRateDto {
	id: number;
	name: string;
	code?: string | null;
	ratePercent: number;
	taxType: TaxRateScope | string;
	isDefault: boolean;
	isActive: boolean;
	sortOrder: number;
}

export interface FinancialPocketLookup {
	id: number;
	name: string;
	pocketType: PocketType | string;
	allowForSalesPayments: boolean;
	openingBalance: number;
	currentBalance?: number | null;
	isNegative: boolean;
	notes?: string | null;
	sortOrder: number;
	isActive: boolean;
	archivedAt?: string | null;
	transactionCount: number;
	accountGroup?: string | null;
	isOperationalFloat?: boolean;
	targetFloatBalance?: number | null;
	floatDeficit?: number | null;
	floatSurplus?: number | null;
	defaultSettlementPocketId?: number | null;
	defaultSettlementPocketName?: string | null;
	defaultFeePercent?: number | null;
	defaultFixedFee?: number | null;
}

export interface CostCategoryItem {
	id: number;
	name: string;
	code?: string | null;
	description?: string | null;
	sortOrder: number;
	isActive: boolean;
	transactionCount: number;
	isPostProfitAllocation?: boolean;
}

export interface PocketBalance {
	id: number;
	name: string;
	pocketType: PocketType | string;
	allowForSalesPayments: boolean;
	openingBalance: number;
	totalInflows: number;
	totalOutflows: number;
	currentBalance: number;
	isNegative: boolean;
	isActive: boolean;
	archivedAt?: string | null;
	sortOrder: number;
	accountGroup?: string | null;
	isOperationalFloat?: boolean;
	targetFloatBalance?: number | null;
	floatDeficit?: number | null;
	floatSurplus?: number | null;
	defaultSettlementPocketId?: number | null;
	defaultFeePercent?: number | null;
	defaultFixedFee?: number | null;
}

export interface PhysicalAccountGroup {
	groupName: string;
	totalBalance: number;
	pocketCount: number;
	pockets: { id: number; name: string; pocketType: string; balance: number }[];
}

export interface BalancesSummary {
	totalBalance: number;
	totalInflows: number;
	totalOutflows: number;
	pockets: PocketBalance[];
	physicalGroups?: PhysicalAccountGroup[];
}

export interface FinancialTransactionItemDto {
	id: number;
	inventoryItemId?: number | null;
	inventorySku?: string | null;
	description: string;
	quantity: number;
	unitPrice: number;
	lineTotal: number;
	costPriceSnapshot?: number | null;
	isTaxExempt?: boolean;
	taxAmount?: number;
}

export interface FinancialTransactionListItem {
	id: number;
	transactionNumber: string;
	type: string;
	direction: 'In' | 'Out' | string;
	pocketId: number;
	pocketName: string;
	pocketType: string;
	subtotalAmount: number;
	discountAmount: number;
	shippingAmount: number;
	amount: number;
	transactionDate: string;
	referenceNumber?: string | null;
	counterpartyName?: string | null;
	notes?: string | null;
	serviceTicketId?: number | null;
	serviceTicketNumber?: string | null;
	customerId?: number | null;
	customerName?: string | null;
	costCategoryId?: number | null;
	costCategoryName?: string | null;
	assetId?: number | null;
	assetTag?: string | null;
	payrollPayoutId?: number | null;
	transferGroupKey?: string | null;
	itemCount: number;
	createdByName: string;
	createdAt: string;
	isVoided: boolean;
	voidedAt?: string | null;
	voidedByName?: string | null;
	voidReason?: string | null;
	isReconciled?: boolean;
	reconciledAt?: string | null;
	reconciledByName?: string | null;
	externalReference?: string | null;
	runningBalance?: number | null;
	distributionRunId?: number | null;
	distributionOwnerId?: number | null;
	taxRateId?: number | null;
	taxRateNameSnapshot?: string | null;
	taxRatePercent?: number;
	taxCalculationMode?: TaxCalculationMode | string;
	taxAmount?: number;
	netAmount?: number;
	serviceTicketIsDeleted?: boolean;
}

export interface FinancialTransactionDetail {
	id: number;
	transactionNumber: string;
	type: string;
	direction: 'In' | 'Out' | string;
	pocketId: number;
	pocketName: string;
	pocketType: string;
	subtotalAmount: number;
	discountAmount: number;
	shippingAmount: number;
	amount: number;
	transactionDate: string;
	referenceNumber?: string | null;
	counterpartyName?: string | null;
	notes?: string | null;
	serviceTicketId?: number | null;
	serviceTicketNumber?: string | null;
	paymentRecordId?: number | null;
	customerId?: number | null;
	customerName?: string | null;
	costCategoryId?: number | null;
	costCategoryName?: string | null;
	assetId?: number | null;
	assetTag?: string | null;
	assetName?: string | null;
	payrollPayoutId?: number | null;
	transferGroupKey?: string | null;
	createdByName: string;
	createdAt: string;
	isVoided: boolean;
	voidedAt?: string | null;
	voidedByName?: string | null;
	voidReason?: string | null;
	items: FinancialTransactionItemDto[];
	overdraftWarning?: boolean;
	resultingPocketBalance?: number | null;
	isReconciled?: boolean;
	reconciledAt?: string | null;
	reconciledByName?: string | null;
	externalReference?: string | null;
	distributionRunId?: number | null;
	distributionOwnerId?: number | null;
	customerPhone?: string | null;
	taxRateId?: number | null;
	taxRateNameSnapshot?: string | null;
	taxRatePercent?: number;
	taxCalculationMode?: TaxCalculationMode | string;
	taxAmount?: number;
	netAmount?: number;
	serviceTicketIsDeleted?: boolean;
}

export interface FinancialTransactionPage {
	items: FinancialTransactionListItem[];
	totalCount: number;
	page: number;
	pageSize: number;
	totalIn: number;
	totalOut: number;
	runningBalanceAvailable?: boolean;
}

export interface SaleReceiptItem {
	id: number;
	inventorySku?: string | null;
	description: string;
	quantity: number;
	unitPrice: number;
	lineTotal: number;
	isTaxExempt?: boolean;
}

export interface SaleReceipt {
	id: number;
	transactionNumber: string;
	type: string;
	transactionDate: string;
	customerName?: string | null;
	customerPhone?: string | null;
	pocketName: string;
	pocketType: string;
	referenceNumber?: string | null;
	notes?: string | null;
	cashierName: string;
	subtotalAmount: number;
	discountAmount: number;
	shippingAmount: number;
	totalAmount: number;
	isVoided: boolean;
	voidReason?: string | null;
	voidedAt?: string | null;
	items: SaleReceiptItem[];
	shopName: string;
	logoUrl?: string | null;
	phoneNumber: string;
	whatsAppNumber: string;
	address: string;
	receiptFooter: string;
	currencyCode: string;
	showPhoneNumber: boolean;
	defaultPaperFormat: PaperFormat | string;
	taxRateName?: string | null;
	taxRatePercent?: number;
	taxCalculationMode?: TaxCalculationMode | string;
	taxAmount?: number;
	netAmount?: number;
	taxRegistrationNumber?: string;
	countryCode?: string;
	showTaxBreakdown?: boolean;
	showTaxRegistrationNumber?: boolean;
	maskPhoneCountryCode?: boolean;
	maskWhatsAppCountryCode?: boolean;
}

export interface PocketMonthlyReconciliationRow {
	pocketId: number;
	pocketName: string;
	pocketType: string;
	openingBalance: number;
	ticketSalesIn: number;
	standaloneSalesIn: number;
	capitalInjectionsIn: number;
	transfersIn: number;
	totalInflows: number;
	purchasesOut: number;
	costsOut: number;
	payrollOut: number;
	refundsOut: number;
	distributionAllocationsOut: number;
	ownerDrawsOut: number;
	transfersOut: number;
	totalOutflows: number;
	netChange: number;
	closingBalance: number;
}

export interface CostCategoryMonthlyRow {
	categoryId?: number | null;
	categoryName: string;
	transactionCount: number;
	totalAmount: number;
	isPostProfitAllocation?: boolean;
}

export interface TaxRateMonthlyRow {
	taxRateName: string;
	taxRatePercent: number;
	scope: string;
	transactionCount: number;
	netTaxableAmount: number;
	taxAmount: number;
}

export interface MonthlyTaxSummary {
	outputTaxCollected: number;
	outputTaxRefunded: number;
	netOutputTax: number;
	inputTaxPaid: number;
	netTaxPayable: number;
	ratesBreakdown: TaxRateMonthlyRow[];
}

export interface MonthlyPnlSummary {
	ticketSalesRevenue: number;
	standaloneSalesRevenue: number;
	grossSalesRevenue: number;
	refundsTotal: number;
	netRevenue: number;
	standaloneSalesCogs: number;
	purchasesTotal: number;
	costsTotal: number;
	payrollPaidTotal: number;
	pendingPayrollEstimate: number;
	totalOperatingOutflows: number;
	netCashflow: number;
	netCashflowAfterPendingPayroll: number;
	ticketPartsCogs?: number;
	totalCogs?: number;
	accrualGrossProfit?: number;
	accrualOperatingProfit?: number;
	distributableBase?: number;
	distributionAllocationsTotal?: number;
	ownerDrawsTotal?: number;
	capitalInjectionsTotal?: number;
	isCashProfitAboveAccrual?: boolean;
	cashVsAccrualDelta?: number;
}

export interface MonthClosureInfo {
	id: number;
	year: number;
	month: number;
	status: string;
	openingTotalBalance: number;
	totalInflows: number;
	totalOutflows: number;
	closingTotalBalance: number;
	notes?: string | null;
	closedByName: string;
	closedAt: string;
	reopenedByName?: string | null;
	reopenedAt?: string | null;
	reopenReason?: string | null;
}

export interface DistributionSummaryDto {
	runId?: number | null;
	status: string;
	distributableBaseAmount: number;
	ownerPoolAmount: number;
	totalOwnerDraws: number;
	totalSavingsTransfers: number;
	totalAllocations: number;
	unallocatedFinalBalance: number;
	executedAt?: string | null;
}

export interface MonthlyFinancialReport {
	year: number;
	month: number;
	monthLabel: string;
	periodStart: string;
	periodEndExclusive: string;
	isClosed: boolean;
	closure?: MonthClosureInfo | null;
	openingTotalBalance: number;
	totalInflows: number;
	totalOutflows: number;
	closingTotalBalance: number;
	totalTransfersIn: number;
	totalTransfersOut: number;
	transfersBalanced: boolean;
	ledgerBalanced: boolean;
	pocketRows: PocketMonthlyReconciliationRow[];
	pnl: MonthlyPnlSummary;
	costsByCategory: CostCategoryMonthlyRow[];
	distribution?: DistributionSummaryDto | null;
	taxSummary?: MonthlyTaxSummary | null;
}

export interface DistributionConfig {
	id: number;
	baseMode: DistributionBaseMode | string;
	defaultSourcePocketId?: number | null;
	defaultSourcePocketName?: string | null;
	remainderTargetPocketId?: number | null;
	remainderTargetPocketName?: string | null;
	defaultOwnerRoundingMode: string;
	defaultOwnerRoundingUnit: number;
	includePendingPayroll: boolean;
	warnCashExceedsAccrual: boolean;
}

export interface DistributionRule {
	id: number;
	name: string;
	code?: string | null;
	ruleType: string;
	actionType: string;
	percentage?: number | null;
	fixedAmount?: number | null;
	headcountSource: string;
	manualHeadcount?: number | null;
	defaultSourcePocketId?: number | null;
	defaultSourcePocketName?: string | null;
	targetPocketId?: number | null;
	targetPocketName?: string | null;
	costCategoryId?: number | null;
	costCategoryName?: string | null;
	roundingMode: string;
	roundingUnit: number;
	sortOrder: number;
	isActive: boolean;
}

export interface DistributionOwner {
	id: number;
	displayName: string;
	shopUserId?: number | null;
	shopUserFullName?: string | null;
	sharePercent: number;
	defaultSourcePocketId?: number | null;
	defaultSourcePocketName?: string | null;
	roundingMode: string;
	roundingUnit: number;
	sortOrder: number;
	isActive: boolean;
}

export interface DistributionFloatPocketInput {
	pocketId: number;
	name: string;
	currentBalance: number;
	targetFloatBalance?: number | null;
}

export interface DistributionComputedLine {
	key: string;
	lineKind: string;
	sourceRuleId?: number | null;
	ownerId?: number | null;
	label: string;
	computedAmount: number;
	roundingAdjustment: number;
	finalAmount: number;
	isOverridden: boolean;
	isSkipped: boolean;
	sourcePocketId?: number | null;
	targetPocketId?: number | null;
	costCategoryId?: number | null;
	actionType?: string | null;
	sortOrder: number;
	notes?: string | null;
}

export interface DistributionCalculationResult {
	distributableBaseAmount: number;
	totalAllocations: number;
	totalSavingsTransfers: number;
	totalFloatReplenishment: number;
	staffPayrollPaid: number;
	staffPayrollPending: number;
	payrollDeductionTotal: number;
	payrollRoundingSweep: number;
	ownerPoolAmount: number;
	totalOwnerDraws: number;
	roundingRemainderAmount: number;
	capitalReinvestmentAmount: number;
	unallocatedFinalBalance: number;
	lines: DistributionComputedLine[];
}

export interface DistributionRunLine {
	id?: number | null;
	key: string;
	lineKind: string;
	sourceRuleId?: number | null;
	ownerId?: number | null;
	label: string;
	computedAmount: number;
	roundingAdjustment: number;
	finalAmount: number;
	isOverridden: boolean;
	isSkipped: boolean;
	sourcePocketId?: number | null;
	sourcePocketName?: string | null;
	targetPocketId?: number | null;
	targetPocketName?: string | null;
	costCategoryId?: number | null;
	costCategoryName?: string | null;
	generatedTransactionId?: number | null;
	transferGroupKey?: string | null;
	sortOrder: number;
	notes?: string | null;
}

export interface DistributionRun {
	id: number;
	year: number;
	month: number;
	status: string;
	baseMode: DistributionBaseMode | string;
	manualDistributableBaseAmount?: number | null;
	distributableBaseAmount: number;
	accrualProfitReference: number;
	totalAllocations: number;
	totalSavingsTransfers: number;
	totalFloatReplenishment: number;
	staffPayrollPaid: number;
	staffPayrollPending: number;
	payrollRoundingSweep: number;
	ownerPoolAmount: number;
	totalOwnerDraws: number;
	roundingRemainderAmount: number;
	remainderTargetPocketId?: number | null;
	remainderTargetPocketName?: string | null;
	capitalReinvestmentAmount: number;
	unallocatedFinalBalance: number;
	notes?: string | null;
	executedByName?: string | null;
	executedAt?: string | null;
	voidedByName?: string | null;
	voidedAt?: string | null;
	voidReason?: string | null;
	createdAt: string;
	updatedAt?: string | null;
	lines: DistributionRunLine[];
}

export interface MonthlyDistributionData {
	year: number;
	month: number;
	monthLabel: string;
	isMonthClosed: boolean;
	baseMode: DistributionBaseMode | string;
	manualDistributableBaseAmount?: number | null;
	cashDistributableBaseReference: number;
	accrualOperatingProfitReference: number;
	isCashProfitAboveAccrual: boolean;
	cashVsAccrualDelta: number;
	warnCashExceedsAccrual: boolean;
	activeShopUsersCount: number;
	activeNonOwnerStaffCount: number;
	config: DistributionConfig;
	rules: DistributionRule[];
	owners: DistributionOwner[];
	floatPockets: DistributionFloatPocketInput[];
	currentRun?: DistributionRun | null;
	preview: DistributionCalculationResult;
}
