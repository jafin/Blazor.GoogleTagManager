type QueryParameterValue = string | null | undefined;
type QueryParameters = Record<string, QueryParameterValue>;
type ScriptAttributes = Record<string, string>;
type EventData = Record<string, unknown>;
type DataLayerValues = Record<string, unknown>;
type ConsentSettings = Record<string, unknown>;

type InitializationOptionsInput = {
    url?: string;
    Url?: string;
    gtmId?: string;
    GtmId?: string;
    attributes?: ScriptAttributes;
    Attributes?: ScriptAttributes;
    debugToConsole?: boolean;
    DebugToConsole?: boolean;
    queryParameters?: QueryParameters;
    QueryParameters?: QueryParameters;
    initialDataLayer?: DataLayerValues;
    InitialDataLayer?: DataLayerValues;
    consentDefaults?: ConsentSettings;
    ConsentDefaults?: ConsentSettings;
}

type NormalizedInitializationOptions = {
    url: string | undefined;
    GTMID: string | undefined;
    attributes: ScriptAttributes;
    debugToConsole: boolean;
    queryParameters: QueryParameters;
    initialDataLayer: DataLayerValues;
    consentDefaults: ConsentSettings;
};

declare global {
    interface Window {
        dataLayer?: EventData[];
        isGTM?: boolean;
    }
}

// Mirrors Google's documented gtag() shim. The consent API reads the array-like `arguments`
// object that gtag() pushes, so it is forwarded as-is instead of as a plain array or object.
const gtag = function () {
    window.dataLayer?.push(arguments as unknown as EventData);
} as (...args: unknown[]) => void;

function hasEntries(values: Record<string, unknown> | null | undefined): boolean
{
    return !!values && Object.keys(values).length > 0;
}

export function buildScriptUrl(
    url: string,
    GTMID: string,
    queryParameters: QueryParameters = {},
    dataLayerName = "dataLayer")
{
    const additionalParameters = Object.entries(queryParameters ?? {})
        .filter(([key, value]) => key && value)
        .map(([key, value]) => `${encodeURIComponent(key)}=${encodeURIComponent(value)}`)
        .join("&");
    const dataLayerParameter = dataLayerName !== "dataLayer" ? `&l=${dataLayerName}` : "";
    const queryString = additionalParameters ? `&${additionalParameters}` : "";

    return `${url}/gtm.js?id=${GTMID}${dataLayerParameter}${queryString}`;
}

function normalizeInitializationOptions(
    urlOrOptions: string | InitializationOptionsInput,
    GTMID?: string,
    attributes?: ScriptAttributes,
    debugToConsole = false,
    queryParameters: QueryParameters = {},
    initialDataLayer: DataLayerValues = {},
    consentDefaults: ConsentSettings = {}): NormalizedInitializationOptions
{
    if (typeof urlOrOptions === "object" && urlOrOptions !== null) {
        return {
            url: urlOrOptions.url ?? urlOrOptions.Url,
            GTMID: urlOrOptions.gtmId ?? urlOrOptions.GtmId,
            attributes: urlOrOptions.attributes ?? urlOrOptions.Attributes ?? {},
            debugToConsole: urlOrOptions.debugToConsole ?? urlOrOptions.DebugToConsole ?? false,
            queryParameters: urlOrOptions.queryParameters ?? urlOrOptions.QueryParameters ?? {},
            initialDataLayer: urlOrOptions.initialDataLayer ?? urlOrOptions.InitialDataLayer ?? {},
            consentDefaults: urlOrOptions.consentDefaults ?? urlOrOptions.ConsentDefaults ?? {}
        };
    }

    return {
        url: urlOrOptions,
        GTMID,
        attributes: attributes ?? {},
        debugToConsole,
        queryParameters: queryParameters ?? {},
        initialDataLayer: initialDataLayer ?? {},
        consentDefaults: consentDefaults ?? {}
    };
}

export function initialize(options: InitializationOptionsInput): void;
export function initialize(
    url: string,
    GTMID: string,
    attributes?: ScriptAttributes,
    debugToConsole?: boolean,
    queryParameters?: QueryParameters,
    initialDataLayer?: DataLayerValues,
    consentDefaults?: ConsentSettings): void;
export function initialize(
    urlOrOptions: string | InitializationOptionsInput,
    GTMID?: string,
    attributes?: ScriptAttributes,
    debugToConsole = false,
    queryParameters: QueryParameters = {},
    initialDataLayer: DataLayerValues = {},
    consentDefaults: ConsentSettings = {})
{
    const initializationOptions = normalizeInitializationOptions(
        urlOrOptions,
        GTMID,
        attributes,
        debugToConsole,
        queryParameters,
        initialDataLayer,
        consentDefaults);

    window.dataLayer = window.dataLayer || [];

    // Consent state and container configuration such as 'gtm.blocklist' are only honoured
    // when they are already in the dataLayer by the time gtm.js runs, so both are pushed
    // before the gtm.start event and before the script element is appended.
    if (hasEntries(initializationOptions.consentDefaults)) {
        gtag("consent", "default", { ...initializationOptions.consentDefaults });

        if (initializationOptions.debugToConsole) {
            console.log(`[GTM]: Consent defaults = ${JSON.stringify(initializationOptions.consentDefaults)}`);
        }
    }

    if (hasEntries(initializationOptions.initialDataLayer)) {
        window.dataLayer.push({ ...initializationOptions.initialDataLayer });

        if (initializationOptions.debugToConsole) {
            console.log(`[GTM]: Initial dataLayer = ${JSON.stringify(initializationOptions.initialDataLayer)}`);
        }
    }

    window.dataLayer.push({
        "gtm.start": Date.now(),
        event: "gtm.js"
    });

    const head = document.getElementsByTagName("head")[0];
    const script = document.createElement("script");
    script.async = true;
    script.src = buildScriptUrl(
        initializationOptions.url as string,
        initializationOptions.GTMID as string,
        initializationOptions.queryParameters);

    for (const [key, value] of Object.entries(initializationOptions.attributes)) {
        script.setAttribute(key, value);
    }

    head.appendChild(script, head);
    window.dataLayer.push({ event: "pageview" });
    window.isGTM = true;

    if (initializationOptions.debugToConsole) {
        console.log(`[GTM]: Configured with URL = ${initializationOptions.url}, and GtmId = ${initializationOptions.GTMID}`);
    }
}

export function updateConsent(consentSettings: ConsentSettings, debugToConsole = false)
{
    window.dataLayer = window.dataLayer || [];

    // Uses the same array-like `arguments` shape as the consent defaults. A plain object pushed
    // through push()/pushEvent() is silently ignored by the consent API.
    gtag("consent", "update", { ...consentSettings });

    if (debugToConsole) {
        console.log(`[GTM]: Consent update = ${JSON.stringify(consentSettings)}`);
    }
}

export function push(data: EventData, debugToConsole = false)
{
    window.dataLayer.push(data);

    if (debugToConsole) {
        console.log(`[GTM]:${JSON.stringify(data)}`);
    }
}

export function pushEvent(eventName: string, eventData: EventData | null, debugToConsole = false)
{
    if (eventData === null) {
        eventData = {};
    }

    eventData.event = eventName;
    push(eventData, debugToConsole);
}

export function pushPageViewEvent(
    eventName: string,
    urlVariableName: string,
    url: string,
    eventData: EventData | null,
    debugToConsole = false)
{
    if (eventData === null) {
        eventData = {};
    }

    eventData[urlVariableName] = url;
    eventData.event = eventName;
    push(eventData, debugToConsole);
}
