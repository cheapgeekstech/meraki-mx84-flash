#!/usr/bin/env bash
# Put the original Meraki firmware back.
exec "$(dirname "$0")/04-flash.sh" "$(source "$(dirname "$0")/common.sh"; echo "$STOCK_ROM")"
