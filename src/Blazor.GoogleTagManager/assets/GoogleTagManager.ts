type QueryParameterValue = string | null | undefined;
type QueryParameters = Record<string, QueryParameterValue>;
type ScriptAttributes = Record<string, string>;
type EventData = Record<string, unknown>;
type DataLayerValues = Record<string, unknown>;
type ConsentSettings = Record<string, unknown>;

const defaultDataLayerName = "dataLayer";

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
    dataLayerName?: string;
    DataLayerName?: string;
}

type NormalizedInitializationOptions = {
    url: string | undefined;
    GTMID: string | undefined;
    attributes: ScriptAttributes;
    debugToConsole: boolean;
    queryParameters: QueryParameters;
    initialDataLayer: DataLayerValues;
    consentDefaults: ConsentSettings;
    dataLayerName: string;
};

declare global {
    interface Window {
        isGTM?: boolean;
    }
}

// The data-layer name configured by initialize(). Every write goes through getDataLayer(),
// so push calls made after initialization target the renamed object as well.
let dataLayerName = defaultDataLayerName;

function getDataLayer(): EventData[]
{
    // The name is only known at runtime, so the window is indexed rather than accessed
    // through a declared property.
    const host = window as unknown as Record<string, EventData[] | undefined>;
    const dataLayer = host[dataLayerName] ??= [];

    // A configured name can collide with a built-in Window member such as `name` or `status`,
    // which ??= would preserve, leaving an opaque "push is not a function" further down.
    if (!Array.isArray(dataLayer)) {
        throw new Error(`[GTM]: window.${dataLayerName} already exists and is not an array.`);
    }

    return dataLayer;
}

// Mirrors Google's documented gtag() shim. The consent API reads the array-like `arguments`
// object that gtag() pushes, so it is forwarded as-is instead of as a plain array or object.
const gtag = function () {
    getDataLayer().push(arguments as unknown as EventData);
} as (...args: unknown[]) => void;

function hasEntries(values: Record<string, unknown> | null | undefined): boolean
{
    return !!values && Object.keys(values).length > 0;
}

export function buildScriptUrl(
    url: string,
    GTMID: string,
    queryParameters: QueryParameters = {},
    dataLayerName = defaultDataLayerName)
{
    const additionalParameters = Object.entries(queryParameters ?? {})
        .filter(([key, value]) => key && value)
        .map(([key, value]) => `${encodeURIComponent(key)}=${encodeURIComponent(value)}`)
        .join("&");
    const dataLayerParameter = dataLayerName !== defaultDataLayerName ? `&l=${encodeURIComponent(dataLayerName)}` : "";
    const queryString = additionalParameters ? `&${additionalParameters}` : "";

    return `${url}/gtm.js?id=${GTMID}${dataLayerParameter}${queryString}`;
}

function normalizeInitializationOptions(options: InitializationOptionsInput): NormalizedInitializationOptions
{
    return {
        url: options.url ?? options.Url,
        GTMID: options.gtmId ?? options.GtmId,
        attributes: options.attributes ?? options.Attributes ?? {},
        debugToConsole: options.debugToConsole ?? options.DebugToConsole ?? false,
        queryParameters: options.queryParameters ?? options.QueryParameters ?? {},
        initialDataLayer: options.initialDataLayer ?? options.InitialDataLayer ?? {},
        consentDefaults: options.consentDefaults ?? options.ConsentDefaults ?? {},
        dataLayerName: options.dataLayerName || options.DataLayerName || defaultDataLayerName
    };
}

export function initialize(options: InitializationOptionsInput)
{
    const initializationOptions = normalizeInitializationOptions(options);

    // Assigned before the first push so the consent defaults and the initial values land in
    // the configured data-layer rather than the default one.
    dataLayerName = initializationOptions.dataLayerName;

    const dataLayer = getDataLayer();

    if (initializationOptions.debugToConsole && dataLayerName !== defaultDataLayerName) {
        console.log(`[GTM]: Data-layer name = ${dataLayerName}`);
    }

    // Consent state and container configuration such as 'gtm.blocklist' are only honoured
    // when they are already in the data-layer by the time gtm.js runs, so both are pushed
    // before the gtm.start event and before the script element is appended.
    if (hasEntries(initializationOptions.consentDefaults)) {
        gtag("consent", "default", { ...initializationOptions.consentDefaults });

        if (initializationOptions.debugToConsole) {
            console.log(`[GTM]: Consent defaults = ${JSON.stringify(initializationOptions.consentDefaults)}`);
        }
    }

    if (hasEntries(initializationOptions.initialDataLayer)) {
        dataLayer.push({ ...initializationOptions.initialDataLayer });

        if (initializationOptions.debugToConsole) {
            console.log(`[GTM]: Initial dataLayer = ${JSON.stringify(initializationOptions.initialDataLayer)}`);
        }
    }

    dataLayer.push({
        "gtm.start": Date.now(),
        event: "gtm.js"
    });

    const head = document.getElementsByTagName("head")[0];
    const script = document.createElement("script");
    script.async = true;
    script.src = buildScriptUrl(
        initializationOptions.url as string,
        initializationOptions.GTMID as string,
        initializationOptions.queryParameters,
        initializationOptions.dataLayerName);

    for (const [key, value] of Object.entries(initializationOptions.attributes)) {
        script.setAttribute(key, value);
    }

    head.appendChild(script, head);
    dataLayer.push({ event: "pageview" });
    window.isGTM = true;

    if (initializationOptions.debugToConsole) {
        console.log(`[GTM]: Configured with URL = ${initializationOptions.url}, and GtmId = ${initializationOptions.GTMID}`);
    }
}

export function updateConsent(consentSettings: ConsentSettings, debugToConsole = false)
{
    // gtag() resolves the configured data-layer through getDataLayer(), which creates the array
    // when it does not exist yet, so the renamed object is targeted here as well.
    // Uses the same array-like `arguments` shape as the consent defaults. A plain object pushed
    // through push()/pushEvent() is silently ignored by the consent API.
    gtag("consent", "update", { ...consentSettings });

    if (debugToConsole) {
        console.log(`[GTM]: Consent update = ${JSON.stringify(consentSettings)}`);
    }
}

export function push(data: EventData, debugToConsole = false)
{
    getDataLayer().push(data);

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
