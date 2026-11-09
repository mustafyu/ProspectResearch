// Talks to our C# web API (src/ProspectResearch.Api).
// The types below mirror the API's JSON shapes in src/ProspectResearch.Api/Contracts/ (AuthContracts.cs,
// LeadContracts.cs). If you change one side, change the other too.

// All requests go to this website's own /api/... addresses, which Next.js forwards to the C# API
// (see "rewrites" in next.config.ts). So the address is empty: "/api/leads" means "on this same site".
// That keeps the login cookie working without any extra setup.
const API_URL = "";

// ---- Errors ----

// Thrown by every function below, with a message that can be shown to the user as it is.
// "status" is the HTTP status code (e.g. 404), or undefined if the server couldn't be reached at all.
// "codes" are the API's error codes (e.g. ["invalidCredentials"]), so a page can show its own translated text.
export class ApiError extends Error {
  readonly status?: number;
  readonly codes: string[];

  constructor(message: string, status?: number, codes: string[] = []) {
    super(message);
    this.status = status;
    this.codes = codes;
  }
}

// Our API sends errors as "problem details" JSON: { "title": ..., "detail": "the message", "status": 400 },
// and the login endpoints add a list of codes: { ..., "codes": ["invalidCredentials"] }.
type ProblemDetails = { detail?: string; title?: string; codes?: string[] };

const UNREACHABLE = "Couldn't reach the server. Is the API running?";

async function request<T>(path: string, init?: RequestInit): Promise<T> {
  let response: Response;
  try {
    response = await fetch(`${API_URL}${path}`, init);
  } catch {
    // fetch only throws when it can't reach the website's server at all.
    throw new ApiError(UNREACHABLE);
  }

  if (!response.ok) {
    const problem = (await response.json().catch(() => null)) as ProblemDetails | null;

    // A server error without our JSON usually means the website couldn't forward the request,
    // because the C# API isn't running.
    if (problem === null && response.status >= 500) {
      throw new ApiError(UNREACHABLE, response.status);
    }

    throw new ApiError(
      problem?.detail ?? problem?.title ?? `The server answered with an error (${response.status}).`,
      response.status,
      problem?.codes ?? [],
    );
  }

  // 204 = "done, nothing to send back" (e.g. logging out): there's no JSON to read.
  if (response.status === 204) {
    return undefined as T;
  }

  return (await response.json()) as T;
}

// ---- Logging in ----

// Who is logged in. Mirrors MeResponse in src/ProspectResearch.Api/Contracts/AuthContracts.cs.
export type Me = { email: string; name: string; isAdmin: boolean };

/**
 * Logs in. On success the API sets the login cookie, and the browser sends it with every later
 * request by itself. On failure it throws an ApiError with codes such as "invalidCredentials"
 * or "lockedOut", or status 429 after too many attempts.
 */
export function login(email: string, password: string): Promise<Me> {
  return request<Me>("/api/auth/login", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ email, password }),
  });
}

/**
 * Creates an account with an invite code, and logs the new user in (the API sets the login cookie).
 * On failure it throws an ApiError with codes, e.g. "invalidInvite", "inviteUsed", "inviteExpired",
 * "nameRequired", or Identity's "PasswordTooShort", "InvalidEmail", "DuplicateEmail"; or status 429.
 */
export function register(inviteCode: string, email: string, name: string, password: string): Promise<Me> {
  return request<Me>("/api/auth/register", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ inviteCode, email, name, password }),
  });
}

/** Logs out: the API tells the browser to delete the login cookie. */
export function logout(): Promise<void> {
  return request<void>("/api/auth/logout", { method: "POST" });
}

// ---- The settings page ----

/**
 * Changes the logged-in user's password. On failure it throws an ApiError with codes such as
 * "PasswordMismatch" (wrong current password) or "PasswordTooShort"; or status 429 after too many attempts.
 */
export function changePassword(currentPassword: string, newPassword: string): Promise<void> {
  return request<void>("/api/account/password", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ currentPassword, newPassword }),
  });
}

/**
 * Deletes the logged-in user's account, then logs them out (the API deletes the cookie).
 * The password confirms it. On failure: ApiError with code "PasswordMismatch", or status 429.
 */
export function deleteAccount(password: string): Promise<void> {
  return request<void>("/api/account/delete", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify({ password }),
  });
}

/** Who is logged in, or null if nobody is (the API answers 401 then). */
export async function getMe(): Promise<Me | null> {
  try {
    return await request<Me>("/api/auth/me", { cache: "no-store" });
  } catch (e) {
    if (e instanceof ApiError && e.status === 401) {
      return null;
    }
    throw e;
  }
}

// ---- The search (POST /api/leads) ----
// Mirrors src/ProspectResearch.Api/Contracts/LeadContracts.cs. Kinds of things come as codes this website
// translates ("openTender", "green"); facts with a source (risk reason, "Ny i området") come as Norwegian sentences.

// What a rental firm can rent out (Core's RentalCategory, in camelCase).
export const rentalCodes = ["lifts", "siteHuts", "scaffolding", "dehumidifiers", "toilets", "lightingTowers"] as const;
export type RentalCode = (typeof rentalCodes)[number];

// radiusKm null = the whole county of each depot.
export type LeadSearchRequest = {
  rents: RentalCode[];
  depots: string[];
  radiusKm: number | null;
  includeBigContractors: boolean;
  includeOpeners: boolean; // also job ads, new companies and new leaders (off by default)
};

export type LeadEventType = "openTender" | "contractWon" | "approvedProject" | "jobAd" | "newLeader" | "newCompany";
export type PlaceBasis = "none" | "source" | "buyer" | "company" | "county" | "buyersHeadOffice";
export type RiskLevel = "unknown" | "green" | "yellow" | "red";
export type HiddenReason = "outsideArea" | "placeUnknown" | "bankrupt" | "bigContractor" | "workNotRented" | "workKindNotRented" | "jobNotOnSite" | "openersOff";

// The kind of work of a tender or contract (Core's TenderRules), what decided it, the "Rammeavtale" and
// "Leie av utstyr" tags, and whether the AI's verdict decided it (with the words it's based on).
export type WorkKind =
  | "unclear" | "building" | "renovation" | "civilWorks" | "demolition" | "electricalLighting" | "telecom" | "services"
  | "elevatorWork" | "subsidyCompetition" | "supplyOrConsultancy" | "roadOperation" | "equipmentHire";
export type Work = {
  kind: WorkKind;
  basis: "none" | "title" | "cpv" | "description" | "ai";
  basisValue: string | null;
  isFrameworkAgreement: boolean;
  isEquipmentHire: boolean;
  decidedByAi: boolean;
  aiQuote: string | null;
};

// Dates come as "2026-11-14" (a day, no time).
export type LeadEvent = {
  type: LeadEventType;
  title: string;
  publishedOn: string;
  deadline: string | null;
  valueNok: number | null;
  winnersOnNotice: number; // more than 1: valueNok is the whole framework agreement's value
  buyerName: string;
  county: string | null;
  place: string | null;
  placeBasis: PlaceBasis;
  distanceKm: number | null;
  depot: string | null;
  newInArea: string | null;
  work: Work | null; // null for job ads, new companies and new leaders
  unsure: boolean; // shown, but nobody can tell if the work uses what the customer rents: tagged "usikker"
  sources: { source: string; url: string }[];
};

// One row: a project (open tender) or a contractor; the first event is the row's main one.
export type Lead = {
  category: "openTender" | "contractWon" | "approvedProject" | "opener";
  name: string;
  orgNumber: string | null;
  risk: { level: RiskLevel; reason: string | null };
  events: LeadEvent[];
  winners: string[]; // a contract won by several companies on one notice: their names (the row is the notice)
};

// When one collection step last ran. "succeededAt" (UTC) is when that step's data is from; null = not yet.
export type CollectorStep = "doffin" | "ted" | "municipalityPoints" | "organisations" | "tenderChecks" | "nav" | "newCompanies" | "leaders";
export type CollectorRun = { step: CollectorStep; succeededAt: string | null; isRunning: boolean; lastRunFailed: boolean };

export type LeadSearchResponse = {
  today: string;
  depots: { name: string; municipality: string }[];
  leads: Lead[];
  hidden: { reason: HiddenReason; events: number; companies: number }[];
  hiddenLeads: Lead[]; // hidden for their kind of work ("Vis skjulte"), same order as leads
  collection: CollectorRun[]; // in the order the steps run
};

// Runs the search. Errors come as ApiError with codes (e.g. "depotNotFound") the page translates.
export function searchLeads(body: LeadSearchRequest): Promise<LeadSearchResponse> {
  return request<LeadSearchResponse>("/api/leads", {
    method: "POST",
    headers: { "Content-Type": "application/json" },
    body: JSON.stringify(body),
  });
}

// Turns any caught error into a message for the user.
export function errorMessage(error: unknown): string {
  return error instanceof Error ? error.message : "Something went wrong.";
}

// True if the API said "401: you're not logged in". The search needs a login, so this happens when the
// login cookie has run out, or the user logged out in another tab. Pages show their own translated text then.
export function isNotLoggedIn(error: unknown): boolean {
  return error instanceof ApiError && error.status === 401;
}
