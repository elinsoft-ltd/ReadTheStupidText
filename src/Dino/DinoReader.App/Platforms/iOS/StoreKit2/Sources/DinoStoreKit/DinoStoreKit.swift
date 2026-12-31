// Slice 390: Dino Reader's StoreKit 2 wrapper. Every function is a plain C function (@_cdecl) that takes its input as a UTF-8 JSON string and a
// request id and answers once through the callback with a UTF-8 JSON string, so IosPurchases.cs needs no Objective-C binding. The answers carry
// the transaction's JWS (`jws`), the proof the Worker verifies against Apple's root. Nothing here keeps state besides the transaction-updates listener.
// Error answers carry only `domain:code` (never the localized text); a failed buy also carries StoreKit's message, for the local trace only.
import Foundation
import StoreKit
import UIKit

public typealias DinoCallback = @convention(c) (Int32, UnsafePointer<CChar>?) -> Void

private func deliver(_ callback: DinoCallback, _ requestId: Int32, _ object: [String: Any]) {
    let data = (try? JSONSerialization.data(withJSONObject: object)) ?? Data("{\"ok\":false,\"error\":\"json\"}".utf8)
    String(decoding: data, as: UTF8.self).withCString { callback(requestId, $0) }
}

private func fail(_ callback: DinoCallback, _ requestId: Int32, _ error: Error, message: String? = nil) {
    let ns = error as NSError
    var answer: [String: Any] = ["ok": false, "error": "\(ns.domain):\(ns.code)"]
    answer["message"] = message
    deliver(callback, requestId, answer)
}

private func millis(_ date: Date?) -> Any {
    guard let date = date else { return NSNull() }
    return Int64(date.timeIntervalSince1970 * 1000)
}

private func idsOf(_ json: UnsafePointer<CChar>) -> [String] {
    let parsed = try? JSONSerialization.jsonObject(with: Data(String(cString: json).utf8))
    return parsed as? [String] ?? []
}

// The only intro offer the plans carry is a free trial; before iOS 17.2 the offer's payment mode is not on the transaction, so an introductory offer counts as the trial.
private func isTrial(_ transaction: Transaction) -> Bool {
    if #available(iOS 17.2, *) {
        return transaction.offer?.paymentMode == .freeTrial
    }
    return transaction.offerType == .introductory
}

// Slice 455: how the transaction was bought, for the purchase usage count: "code" (an offer code), "trial" (the free trial) or "paid". Nothing else leaves the device.
private func offerKind(_ transaction: Transaction) -> String {
    if transaction.offerType == .code {
        return "code"
    }
    return isTrial(transaction) ? "trial" : "paid"
}

// Slice 502: true when StoreKit says the transaction came from the sandbox (TestFlight and sandbox testers) or from Xcode's StoreKit testing; a production purchase is never a test. Transaction.environment is iOS 16+.
private func isTestEnvironment(_ transaction: Transaction) -> Bool {
    if #available(iOS 16.0, *) {
        return transaction.environment == .sandbox || transaction.environment == .xcode
    }
    return false
}

private func describe(_ transaction: Transaction, jws: String) -> [String: Any] {
    return [
        "productId": transaction.productID,
        "id": String(transaction.id),
        "originalId": String(transaction.originalID),
        "purchasedAt": millis(transaction.purchaseDate),
        "originalPurchasedAt": millis(transaction.originalPurchaseDate),
        "expiresAt": millis(transaction.expirationDate),
        "trial": isTrial(transaction),
        "offer": offerKind(transaction),
        "test": isTestEnvironment(transaction),
        "revoked": transaction.revocationDate != nil,
        "jws": jws,
    ]
}

/// 1 when this device may make purchases (Screen Time restrictions answer 0), else 0.
@_cdecl("dino_sk_can_pay")
public func dinoSkCanPay() -> Int32 {
    return AppStore.canMakePayments ? 1 : 0
}

/// The product's ISO 4217 currency code, or null when it is not a real one. `priceFormatStyle` is iOS 15.0+ (back-deployed before iOS 16); Apple documents that before iOS 16 it can, in uncommon cases (a server error, StoreKit Testing),
/// carry a sentinel locale `xx_XX`, so a code that is not three letters, or is `XXX` (ISO's "no currency"), is sent as null and the app saves no price under it (review 647bcd 8; the C# side checks it again in PriceAnswerJudge.CurrencyOf).
private func currencyOf(_ product: Product) -> Any {
    let code = product.priceFormatStyle.currencyCode
    let isReal = code.count == 3 && code.allSatisfy { $0.isASCII && $0.isLetter } && code.uppercased() != "XXX"
    return isReal ? (code as Any) : (NSNull() as Any) // each branch typed as Any on its own: no reliance on the return type to join String and NSNull
}

/// Prices: `{"ok":true,"products":[{"id","price","amount","currency","trial","eligible"}],"invalid":[ids]}`; `price` is the App Store's own text in the storefront's currency, `currency` its ISO 4217 code (Slice 647: saved prices are kept only in one currency).
@_cdecl("dino_sk_products")
public func dinoSkProducts(_ idsJson: UnsafePointer<CChar>, _ requestId: Int32, _ callback: DinoCallback) {
    let ids = idsOf(idsJson)
    Task {
        do {
            let found = try await Product.products(for: ids)
            var products: [[String: Any]] = []
            for product in found {
                let offer = product.subscription?.introductoryOffer
                // Slice 397: `eligible` is this Apple ID's own answer (isEligibleForIntroOffer, per subscription group), null for a product that is not a subscription.
                var eligible: Any = NSNull()
                if let info = product.subscription {
                    eligible = await info.isEligibleForIntroOffer
                }
                // Slice 775 part A: `amount` is the plain number of `product.price` (a Decimal) as text with a dot, "1.99"; the buyer's own price in the storefront's currency. Apple's normal price is not here: part B reads it from our server.
                products.append(["id": product.id, "price": product.displayPrice, "amount": "\(product.price)", "currency": currencyOf(product), "trial": offer?.paymentMode == .freeTrial, "eligible": eligible])
            }
            let missing = ids.filter { id in !found.contains { $0.id == id } }
            // Slice 775 part B: `storefront` is the App Store storefront's three-letter country (ISO 3166-1 alpha-3), read with each price read and never kept; null when StoreKit gives none.
            var storefront: Any = NSNull()
            if let current = await Storefront.current { storefront = current.countryCode }
            deliver(callback, requestId, ["ok": true, "products": products, "invalid": missing, "storefront": storefront])
        } catch {
            fail(callback, requestId, error)
        }
    }
}

// Slice 721: why a Buy failed, as a fixed number per StoreKit case (a Swift enum's own NSError code is only its position, which can move between SDKs). 200001-200099 is StoreKitError,
// 200101-200199 Product.PurchaseError, 200201 on this wrapper's own exits. The numbers are in the usage counts: never reuse or renumber one.
private enum BuyFailure {
    static let noProduct = 200_201
    static let unverified = 200_202
    static let unknownResult = 200_203
}

private func buyFailureCode(_ error: Error) -> Int? {
    if let known = error as? StoreKitError {
        switch known {
        case .networkError: return 200_001
        case .systemError: return 200_002
        case .userCancelled: return 200_003
        case .notAvailableInStorefront: return 200_004
        case .notEntitled: return 200_005
        case .unknown: return 200_006
        default: return 200_099 // a case of a newer SDK
        }
    }
    if let known = error as? Product.PurchaseError {
        switch known {
        case .invalidQuantity: return 200_101
        case .productUnavailable: return 200_102
        case .purchaseNotAllowed: return 200_103
        case .ineligibleForOffer: return 200_104
        case .invalidOfferIdentifier: return 200_105
        case .invalidOfferPrice: return 200_106
        case .invalidOfferSignature: return 200_107
        case .missingOfferParameters: return 200_108
        default: return 200_199 // a case of a newer SDK
        }
    }
    return nil
}

// What StoreKit wrapped (the network or system error), else the error itself.
private func buyFailureCause(_ error: Error) -> Error {
    if let known = error as? StoreKitError {
        switch known {
        case .networkError(let inner): return inner
        case .systemError(let inner): return inner
        default: break
        }
    }
    return error
}

// Slice 721: StoreKit can also throw the cancel, alone or wrapped in its system error: it is a cancel, not a failure.
private func isUserCancel(_ error: Error) -> Bool {
    guard let known = error as? StoreKitError else { return false }
    switch known {
    case .userCancelled: return true
    case .systemError(let inner): return isUserCancel(inner)
    default: return false
    }
}

// `domain:code` of the cause, for the local trace only.
private func buyFailureKind(_ error: Error) -> String {
    let ns = buyFailureCause(error) as NSError
    return "\(ns.domain):\(ns.code)"
}

// `message` is StoreKit's own text (no account, price or token), for the local trace only, never for an event.
private func failBuy(_ callback: DinoCallback, _ requestId: Int32, code: Int, kind: String, message: String? = nil) {
    var answer: [String: Any] = ["ok": true, "outcome": "failed", "error": "DinoStoreKit:\(code)", "kind": kind]
    answer["message"] = message
    deliver(callback, requestId, answer)
}

/// Buys one product: `{"ok":true,"outcome":"bought|cancelled|pending|failed","transaction":{...}}`; a failed one also has `error` (`DinoStoreKit:<number>`, or StoreKit's `domain:code` for an error of another kind) and `kind` (for the trace);
/// a verified purchase is finished here (the entitlement stays in `currentEntitlements`).
@_cdecl("dino_sk_buy")
public func dinoSkBuy(_ productId: UnsafePointer<CChar>, _ requestId: Int32, _ callback: DinoCallback) {
    let id = String(cString: productId)
    Task {
        do {
            guard let product = try await Product.products(for: [id]).first else {
                failBuy(callback, requestId, code: BuyFailure.noProduct, kind: "no-product")
                return
            }
            switch try await product.purchase() {
            case .success(let verification):
                guard case .verified(let transaction) = verification else {
                    failBuy(callback, requestId, code: BuyFailure.unverified, kind: "unverified")
                    return
                }
                let answer = describe(transaction, jws: verification.jwsRepresentation)
                await transaction.finish()
                deliver(callback, requestId, ["ok": true, "outcome": "bought", "transaction": answer])
            case .userCancelled:
                deliver(callback, requestId, ["ok": true, "outcome": "cancelled"])
            case .pending:
                deliver(callback, requestId, ["ok": true, "outcome": "pending"])
            @unknown default:
                failBuy(callback, requestId, code: BuyFailure.unknownResult, kind: "unknown-result")
            }
        } catch {
            if isUserCancel(error) {
                deliver(callback, requestId, ["ok": true, "outcome": "cancelled"]) // the same answer as the result's cancel
                return
            }
            let message = buyFailureCause(error).localizedDescription
            guard let code = buyFailureCode(error) else {
                fail(callback, requestId, error, message: message)
                return
            }
            failBuy(callback, requestId, code: code, kind: buyFailureKind(error), message: message)
        }
    }
}

/// What the Apple ID owns now, read silently (no password prompt): `{"ok":true,"transactions":[{...}],"latest":[{...}]}`. `transactions` are the verified, unrevoked, unexpired
/// entitlements (an unverified transaction grants nothing and is left out, as Apple's docs say; `incomplete` is true when that happened, so the caller reports it once); `latest` is the newest verified transaction of each product id given (the subscription plans), expired or not, so a lapsed plan is seen as lapsed rather than as unknown.
@_cdecl("dino_sk_entitlements")
public func dinoSkEntitlements(_ idsJson: UnsafePointer<CChar>, _ requestId: Int32, _ callback: DinoCallback) {
    let latestIds = idsOf(idsJson)
    Task {
        var items: [[String: Any]] = []
        var incomplete = false // an entitlement StoreKit could not verify: left out, only reported
        for await result in Transaction.currentEntitlements {
            guard case .verified(let transaction) = result else { incomplete = true; continue }
            guard transaction.revocationDate == nil else { continue }
            items.append(describe(transaction, jws: result.jwsRepresentation))
        }
        var latest: [[String: Any]] = []
        for id in latestIds {
            guard let result = await Transaction.latest(for: id) else { continue }
            guard case .verified(let transaction) = result else { incomplete = true; continue }
            latest.append(describe(transaction, jws: result.jwsRepresentation))
        }
        deliver(callback, requestId, ["ok": true, "transactions": items, "latest": latest, "incomplete": incomplete])
    }
}

/// The Restore purchases button: asks the App Store to sync (it may ask for the Apple ID password); read `dino_sk_entitlements` afterwards. `{"ok":true}`.
@_cdecl("dino_sk_restore")
public func dinoSkRestore(_ requestId: Int32, _ callback: DinoCallback) {
    Task {
        do {
            try await AppStore.sync()
            deliver(callback, requestId, ["ok": true])
        } catch {
            fail(callback, requestId, error)
        }
    }
}

/// Apple's own "Redeem Code" sheet (iOS 16 and newer): `{"ok":true}`, or `{"ok":false,"error":"unsupported"}` where the caller opens the web address instead.
@_cdecl("dino_sk_redeem")
public func dinoSkRedeem(_ requestId: Int32, _ callback: DinoCallback) {
    Task { @MainActor in
        guard #available(iOS 16.0, *),
              let scene = UIApplication.shared.connectedScenes.compactMap({ $0 as? UIWindowScene }).first else {
            deliver(callback, requestId, ["ok": false, "error": "unsupported"])
            return
        }
        do {
            try await AppStore.presentOfferCodeRedeemSheet(in: scene)
            deliver(callback, requestId, ["ok": true])
        } catch {
            fail(callback, requestId, error)
        }
    }
}

/// Apple's own "Manage Subscriptions" sheet (iOS 15 and newer), which also lists sandbox (TestFlight) subscriptions that the web page never shows (Slice 384). Answers when the sheet closes: `{"ok":true}`, or
/// `{"ok":false,"error":"no-scene"}` (no foreground window scene), `"unsupported"` (an iOS app running on a Mac) or the StoreKit `domain:code` of a failure; the caller opens the web address only for the first two.
@_cdecl("dino_sk_manage_subscriptions")
public func dinoSkManageSubscriptions(_ requestId: Int32, _ callback: DinoCallback) {
    Task { @MainActor in
        if ProcessInfo.processInfo.isiOSAppOnMac {
            deliver(callback, requestId, ["ok": false, "error": "unsupported"])
            return
        }
        let scenes = UIApplication.shared.connectedScenes.compactMap { $0 as? UIWindowScene }
        guard let scene = scenes.first(where: { $0.activationState == .foregroundActive }) ?? scenes.first(where: { $0.activationState == .foregroundInactive }) else { // never a background scene: the sheet cannot show there, and "no-scene" opens the web page instead
            deliver(callback, requestId, ["ok": false, "error": "no-scene"])
            return
        }
        do {
            try await AppStore.showManageSubscriptions(in: scene)
            deliver(callback, requestId, ["ok": true])
        } catch {
            fail(callback, requestId, error)
        }
    }
}

private var updatesTask: Task<Void, Never>?

/// Starts the one `Transaction.updates` listener (renewals, Ask to Buy approvals, purchases made elsewhere): each verified one is finished and reported as `{"event":"updated","productId":...}` with request id 0.
@_cdecl("dino_sk_start_updates")
public func dinoSkStartUpdates(_ callback: DinoCallback) {
    if updatesTask != nil { return }
    updatesTask = Task.detached {
        for await result in Transaction.updates {
            guard case .verified(let transaction) = result else { continue }
            await transaction.finish()
            deliver(callback, 0, ["ok": true, "event": "updated", "productId": transaction.productID])
        }
    }
}
