#!/usr/bin/env bash
set -euo pipefail

url=http://127.0.0.1:5099
curl -s -o /dev/null -m 5 "$url" && { echo "FAIL something already answers on $url"; exit 1; }

"$1" --urls "$url" --Logging:LogLevel:Default=Warning &
server=$!
trap 'kill "$server" 2> /dev/null' EXIT

attempts=30
for (( attempt = 1; ; attempt++ )); do
    kill -0 "$server" || { echo "FAIL the server exited"; exit 1; }
    curl -s -o /dev/null -m 5 "$url/items/1" && break
    (( attempt < attempts )) || { echo "FAIL the server did not start on $url"; exit 1; }
    sleep 1
done

check() {
    local response status body
    response=$(curl -sS -m 10 -w '\n%{http_code}' "${@:5}" "$url$4") \
        || { echo "FAIL $1: curl exit code $?"; exit 1; }
    status=${response##*$'\n'}
    body=${response%$'\n'*}

    if [[ $status != "$2" ]] || ! printf '%s' "$body" | jq -Rse "$3" > /dev/null; then
        echo "FAIL $1: $status $body"
        exit 1
    fi

    echo "ok   $1: $status"
}

check "route value" 200 'fromjson | .quantity == 7' /items/7
check "filter short circuit" 404 '. == ""' /items/0
check "query values" 200 'fromjson | .[0].quantity == 5' '/items?page=2&size=5'
check "header value" 200 '. == "contoso"' /tenant -H 'X-Tenant: contoso'
check "arrays and string values" 200 'fromjson == 4' '/tags?ids=1&ids=2&tags=a&tags=b'
check "explicit route and query values" 200 '. == "Dark 2026-10-25 SKU-42"' '/products/Dark?day=2026-10-25&sku=SKU-42'
check "request, stream, token" 200 '. == "POST hello"' /echo -d hello
check "context, response, user, pipe" 200 '. == "/inspect 200 False hello"' /inspect -d hello
check "json body" 200 'fromjson | .name == "pen"' /items --json '{"name":"pen","quantity":2}'
check "validation error keys" 400 'fromjson | .errors | keys == ["name", "quantity"]' \
    /items --json '{"name":"","quantity":0}'
check "validation error codes" 400 'fromjson | .errorCodes == {"name": ["NotEmpty"], "quantity": ["GreaterThan"]}' \
    /items --json '{"name":"","quantity":0}'
check "nullable member, null is valid" 200 'fromjson | has("discount") and .discount == null' \
    /items --json '{"name":"pen","quantity":2}'
check "nullable member, valid value" 200 'fromjson | .discount == 5' \
    /items --json '{"name":"pen","quantity":2,"discount":5}'
check "nullable member, bad value" 400 'fromjson | .errors | keys == ["discount"]' \
    /items --json '{"name":"pen","quantity":2,"discount":0}'
check "nullable member, bad value code" 400 'fromjson | .errorCodes == {"discount": ["GreaterThan"]}' \
    /items --json '{"name":"pen","quantity":2,"discount":0}'
check "message provider" 400 'fromjson | .errors == {"discount": ["'"'"'Discount'"'"' must exceed 0.0."]}' \
    /items --json '{"name":"pen","quantity":2,"discount":0}'
check "malformed json body" 400 'fromjson | has("errors") and [.errorCodes[][]] == ["Json"]' /items --json '{"name":'
check "chosen validator" 400 'fromjson | .errors | keys == ["postalCode"]' \
    /addresses -X PUT --json '{"city":"Paris","postalCode":""}'
check "chosen validator, valid body" 200 '. == ""' /addresses -X PUT --json '{"city":"Paris","postalCode":"75001"}'
check "enum name" 200 '. == "shipped"' /shipments --json '{"status":"shipped"}'
check "unknown enum name" 400 \
    'fromjson | .errors == {"status": ["'"'"'Status'"'"' must be a defined ShipmentStatus name."]}' \
    /shipments --json '{"status":"Lost"}'
check "json name below a nested member" 400 'fromjson | .errors | keys == ["destination.postalCode"]' \
    /shipments --json '{"status":"shipped","destination":{"city":"Paris","postalCode":""}}'
check "disabled validation" 200 '. == ""' /items/unchecked --json '{"name":"","quantity":0}'
check "file" 200 '. == "note.txt 6"' /files -F 'file=@-;filename=note.txt' <<< hello
check "file collection" 200 '. == "a.txt,b.txt"' /files/many -F "a=@$0;filename=a.txt" -F "b=@$0;filename=b.txt"
check "as parameters" 200 'fromjson | .term == "books"' '/search/books?page=2'
check "as parameters with a body member" 200 '. == "5:pen:2"' /items/5 -X PUT --json '{"name":"pen","quantity":2}'
check "as parameters validated through the group" 400 'fromjson | .errors | keys == ["name", "quantity"]' \
    /items/5 -X PUT --json '{"name":"","quantity":0}'
check "bind async" 200 '. == "page 3"' '/paged?page=3'
check "bind async with parameter info" 200 '. == "location Location"' /locate
check "bindable from http context" 200 '. == "eu@region"' '/region?code=eu'
check "filter factory" 200 '. == "Handle: hello ada"' '/greet?name=ada'
check "typed results" 200 'fromjson | .quantity == 3' '/stock?name=pen&quantity=3'
check "async stream" 200 'fromjson | map(.name) == ["first", "second"]' /items/stream
check "void" 200 '. == ""' /items -X DELETE
check "scoped constructor dependency" 200 '. == "welcome ada"' '/welcome?name=ada'
check "keyed constructor dependency" 200 '. == "HEY"' '/shout?text=hey'
check "disposable endpoint" 200 '. == "disposable False"' /disposable
query='page=2&size=5&note=hi&on=2026-12-01&sku=SKU-1&ids=1&ids=2&tags=a&tags=b&code=eu&Skip=1&Take=2&callback=http://e/'
check "all parameter kinds" 200 \
    '. == "7 Dark 2 5 hi 2026-12-01 SKU-1 2 2 contoso eu@region 1-2 pen /all/7/Dark POST 200 False True http://e/"' \
    "/all/7/Dark?$query" -H 'X-Tenant: contoso' --json '{"name":"pen","quantity":2}'
check "openapi validation problem" 200 \
    'fromjson | .paths["/items"].post.responses["400"].content["application/problem+json"].schema.allOf
        | .[0]["$ref"] == "#/components/schemas/HttpValidationProblemDetails"
            and .[1].properties.errorCodes.additionalProperties.items.type == ["null", "string"]' \
    /openapi/v1.json
check "openapi merged 400" 200 \
    'fromjson | .paths["/stock"].get.responses["400"].content
        | has("application/json") and has("application/problem+json")' \
    /openapi/v1.json
