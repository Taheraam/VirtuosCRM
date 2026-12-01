$(function () {
  "use strict";

  const DEAL_STAGES = [
    "Prospecting",
    "Qualified",
    "Proposal",
    "Negotiation",
    "ClosedWon",
    "ClosedLost"
  ];

  // If served directly from CrmApi (http://localhost:5080/), use same origin;
  // if opened from file:// or Live Server, default to http://localhost:5080.
  let apiBase = detectDefaultApiBase();
  $("#api-base-input").val(apiBase);

  let accountsCache = [];
  let contactsCache = [];
  let searchTimer = null;

  function detectDefaultApiBase() {
    if (window.location.protocol.startsWith("http") && window.location.port === "5080") {
      return window.location.origin;
    }
    if (window.location.protocol.startsWith("http") && !window.location.port) {
      return window.location.origin;
    }
    return "http://localhost:5080";
  }

  function endpoint(path) {
    return apiBase.replace(/\/+$/, "") + path;
  }

  function escapeHtml(value) {
    if (value === null || value === undefined) return "";
    return String(value)
      .replace(/&/g, "&amp;")
      .replace(/</g, "&lt;")
      .replace(/>/g, "&gt;")
      .replace(/"/g, "&quot;")
      .replace(/'/g, "&#39;");
  }

  function formatCurrency(amount) {
    return new Intl.NumberFormat("en-US", {
      style: "currency",
      currency: "USD",
      maximumFractionDigits: 0
    }).format(Number(amount) || 0);
  }

  function showToast(message, isError = false) {
    const $toast = $("#toast");
    $toast
      .removeClass("hidden toast-success toast-error")
      .addClass(isError ? "toast-error" : "toast-success")
      .text(message);

    clearTimeout($toast.data("timer"));
    const timer = setTimeout(() => $toast.addClass("hidden"), 4000);
    $toast.data("timer", timer);
  }

  function extractErrorMessage(xhr) {
    if (xhr.responseJSON && xhr.responseJSON.message) {
      return xhr.responseJSON.message;
    }
    if (xhr.responseJSON && xhr.responseJSON.errors) {
      return Object.values(xhr.responseJSON.errors).flat().join(" ");
    }
    return xhr.statusText || "Request failed";
  }

  function setConnectionState(ok) {
    const $pill = $("#connection-status");
    $pill.removeClass("status-pending status-ok status-err");
    if (ok) {
      $pill.addClass("status-ok").text("API Connected");
    } else {
      $pill.addClass("status-err").text("API Unreachable");
    }
  }

  // -------------------- INITIALIZATION & DATA LOADING --------------------

  function loadAll() {
    loadAccounts()
      .then(() => Promise.all([loadContacts(), loadDeals(), loadSyncLogs()]))
      .then(() => setConnectionState(true))
      .catch((xhr) => {
        setConnectionState(false);
        if (!xhr || xhr.status === 0) {
          showToast(
            "Unable to reach CrmApi at " + apiBase + " — run: dotnet run --project src/CrmApi",
            true
          );
        } else {
          showToast("API error (" + xhr.status + "): " + extractErrorMessage(xhr), true);
        }
      });
  }

  function loadAccounts() {
    return $.ajax({
      url: endpoint("/api/accounts"),
      method: "GET",
      dataType: "json"
    }).done(function (accounts) {
      accountsCache = accounts;
      $("#kpi-accounts").text(accounts.length);
      populateAccountDropdowns(accounts);
    });
  }

  function populateAccountDropdowns(accounts) {
    const options = accounts
      .map((a) => `<option value="${a.id}">${escapeHtml(a.name)}</option>`)
      .join("");

    const currentFormVal = $("#accountId").val();
    $("#accountId").html('<option value="">(Unassigned)</option>' + options).val(currentFormVal);

    const currentFilterVal = $("#contact-account-filter").val();
    $("#contact-account-filter").html('<option value="">All Accounts</option>' + options).val(currentFilterVal);

    $("#dealAccountId").html(options || '<option value="">No Accounts</option>');
  }

  function loadContacts() {
    const params = {};
    const search = $("#contact-search").val().trim();
    const accountId = $("#contact-account-filter").val();
    if (search) params.search = search;
    if (accountId) params.accountId = accountId;

    return $.ajax({
      url: endpoint("/api/contacts"),
      method: "GET",
      data: params,
      dataType: "json"
    }).done(function (contacts) {
      contactsCache = contacts;
      if (!search && !accountId) {
        $("#kpi-contacts").text(contacts.length);
      }
      renderContactsTable(contacts);
      populateDealContactsDropdown(contacts);
    });
  }

  function populateDealContactsDropdown(contacts) {
    const options = contacts
      .map((c) => `<option value="${c.id}">${escapeHtml(c.firstName + " " + c.lastName)}</option>`)
      .join("");
    $("#dealContactId").html('<option value="">(None)</option>' + options);
  }

  function renderContactsTable(contacts) {
    const $tbody = $("#contacts-tbody");
    if (!contacts.length) {
      $tbody.html('<tr><td colspan="6" class="empty-state">No contacts match your filter.</td></tr>');
      return;
    }

    const rows = contacts.map(function (c) {
      const sourceBadgeClass =
        c.source === "Connector"
          ? "badge-connector"
          : c.source === "SoapApi"
          ? "badge-soap"
          : "badge-manual";

      const accountHtml = c.accountName
        ? `<span class="badge badge-account">${escapeHtml(c.accountName)}</span>`
        : '<span class="muted">(Unassigned)</span>';

      const details = [c.jobTitle, c.phone].filter(Boolean).map(escapeHtml).join(" &bull; ") || "—";

      return `
        <tr data-id="${c.id}">
          <td><strong>${escapeHtml(c.firstName)} ${escapeHtml(c.lastName)}</strong></td>
          <td>${escapeHtml(c.email)}</td>
          <td>${accountHtml}</td>
          <td>${details}</td>
          <td><span class="badge ${sourceBadgeClass}">${escapeHtml(c.source)}</span></td>
          <td class="actions-col">
            <button type="button" class="btn btn-secondary btn-sm btn-edit" data-id="${c.id}">Edit</button>
            <button type="button" class="btn btn-danger btn-sm btn-delete" data-id="${c.id}">Delete</button>
          </td>
        </tr>`;
    });

    $tbody.html(rows.join(""));
  }

  // -------------------- CONTACTS CRUD ($.ajax, NO PAGE RELOAD) --------------------

  $("#contact-form").on("submit", function (e) {
    e.preventDefault();

    const id = $("#contact-id").val();
    const accountVal = $("#accountId").val();
    const payload = {
      accountId: accountVal ? parseInt(accountVal, 10) : null,
      firstName: $("#firstName").val().trim(),
      lastName: $("#lastName").val().trim(),
      email: $("#email").val().trim(),
      phone: $("#phone").val().trim() || null,
      jobTitle: $("#jobTitle").val().trim() || null
    };

    if (!payload.firstName || !payload.lastName || !payload.email) {
      showToast("First Name, Last Name, and Email are required.", true);
      return;
    }

    const isEdit = Boolean(id);
    $.ajax({
      url: isEdit ? endpoint("/api/contacts/" + id) : endpoint("/api/contacts"),
      method: isEdit ? "PUT" : "POST",
      contentType: "application/json",
      data: JSON.stringify(payload),
      dataType: "json"
    })
      .done(function (saved) {
        resetContactForm();
        loadContacts();
        showToast((isEdit ? "Updated " : "Created ") + saved.firstName + " " + saved.lastName);
      })
      .fail(function (xhr) {
        showToast(extractErrorMessage(xhr), true);
      });
  });

  // Event delegation for dynamically rendered Edit / Delete buttons
  $("#contacts-tbody").on("click", ".btn-edit", function () {
    const id = Number($(this).data("id"));
    const contact = contactsCache.find((c) => c.id === id);
    if (!contact) return;

    $("#contact-id").val(contact.id);
    $("#firstName").val(contact.firstName);
    $("#lastName").val(contact.lastName);
    $("#email").val(contact.email);
    $("#phone").val(contact.phone || "");
    $("#jobTitle").val(contact.jobTitle || "");
    $("#accountId").val(contact.accountId ? String(contact.accountId) : "");

    $("#contact-form-title").text("Edit Contact #" + contact.id);
    $("#form-mode-badge").text("PUT /api/contacts/" + contact.id);
    $("#btn-save-contact").text("Update Contact");
    $("#btn-cancel-edit").removeClass("hidden");
  });

  $("#contacts-tbody").on("click", ".btn-delete", function () {
    const id = Number($(this).data("id"));
    const contact = contactsCache.find((c) => c.id === id);
    const label = contact ? `${contact.firstName} ${contact.lastName}` : `#${id}`;

    if (!window.confirm(`Delete contact "${label}"?`)) {
      return;
    }

    $.ajax({
      url: endpoint("/api/contacts/" + id),
      method: "DELETE"
    })
      .done(function () {
        if (Number($("#contact-id").val()) === id) {
          resetContactForm();
        }
        loadContacts();
        showToast("Deleted contact " + label);
      })
      .fail(function (xhr) {
        showToast(extractErrorMessage(xhr), true);
      });
  });

  $("#btn-cancel-edit").on("click", resetContactForm);

  function resetContactForm() {
    $("#contact-form")[0].reset();
    $("#contact-id").val("");
    $("#contact-form-title").text("Add Contact");
    $("#form-mode-badge").text("POST /api/contacts");
    $("#btn-save-contact").text("Save Contact");
    $("#btn-cancel-edit").addClass("hidden");
  }

  $("#contact-search").on("keyup search", function () {
    clearTimeout(searchTimer);
    searchTimer = setTimeout(loadContacts, 200);
  });

  $("#contact-account-filter").on("change", loadContacts);
  $("#btn-refresh-contacts").on("click", loadContacts);

  // -------------------- DEALS PIPELINE --------------------

  function loadDeals() {
    const stage = $("#deal-stage-filter").val();
    const params = stage ? { stage } : {};

    return $.ajax({
      url: endpoint("/api/deals"),
      method: "GET",
      data: params,
      dataType: "json"
    }).done(function (deals) {
      if (!stage) {
        const total = deals.reduce((acc, d) => acc + (Number(d.amount) || 0), 0);
        $("#kpi-pipeline").text(formatCurrency(total));
      }
      renderDealsTable(deals);
    });
  }

  function renderDealsTable(deals) {
    const $tbody = $("#deals-tbody");
    if (!deals.length) {
      $tbody.html('<tr><td colspan="6" class="empty-state">No deals found.</td></tr>');
      return;
    }

    const rows = deals.map(function (d) {
      const stageOptions = DEAL_STAGES.map(
        (s) => `<option value="${s}" ${s === d.stage ? "selected" : ""}>${s}</option>`
      ).join("");

      return `
        <tr data-deal='${escapeHtml(JSON.stringify(d))}'>
          <td><strong>${escapeHtml(d.title)}</strong></td>
          <td>${escapeHtml(d.accountName || ("Account #" + d.accountId))}</td>
          <td>${escapeHtml(d.contactName || "—")}</td>
          <td>${formatCurrency(d.amount)}</td>
          <td>
            <select class="stage-select" data-id="${d.id}">
              ${stageOptions}
            </select>
          </td>
          <td class="actions-col">
            <button type="button" class="btn btn-danger btn-sm btn-delete-deal" data-id="${d.id}">Delete</button>
          </td>
        </tr>`;
    });

    $tbody.html(rows.join(""));
  }

  $("#deal-form").on("submit", function (e) {
    e.preventDefault();
    const payload = {
      accountId: parseInt($("#dealAccountId").val(), 10),
      contactId: $("#dealContactId").val() ? parseInt($("#dealContactId").val(), 10) : null,
      title: $("#dealTitle").val().trim(),
      amount: parseFloat($("#dealAmount").val()) || 0,
      stage: $("#dealStage").val()
    };

    if (!payload.title || !payload.accountId) {
      showToast("Deal title and account are required.", true);
      return;
    }

    $.ajax({
      url: endpoint("/api/deals"),
      method: "POST",
      contentType: "application/json",
      data: JSON.stringify(payload),
      dataType: "json"
    })
      .done(function (created) {
        $("#deal-form")[0].reset();
        loadDeals();
        showToast("Created deal: " + created.title);
      })
      .fail(function (xhr) {
        showToast(extractErrorMessage(xhr), true);
      });
  });

  $("#deals-tbody").on("change", ".stage-select", function () {
    const $select = $(this);
    const deal = JSON.parse($select.closest("tr").attr("data-deal"));
    const newStage = $select.val();

    $.ajax({
      url: endpoint("/api/deals/" + deal.id),
      method: "PUT",
      contentType: "application/json",
      data: JSON.stringify({
        accountId: deal.accountId,
        contactId: deal.contactId,
        title: deal.title,
        amount: deal.amount,
        stage: newStage,
        closeDate: deal.closeDate
      }),
      dataType: "json"
    })
      .done(function () {
        loadDeals();
        showToast(`Deal "${deal.title}" moved to ${newStage}`);
      })
      .fail(function (xhr) {
        showToast(extractErrorMessage(xhr), true);
      });
  });

  $("#deals-tbody").on("click", ".btn-delete-deal", function () {
    const id = Number($(this).data("id"));
    $.ajax({
      url: endpoint("/api/deals/" + id),
      method: "DELETE"
    })
      .done(function () {
        loadDeals();
        showToast("Deal #" + id + " deleted.");
      })
      .fail(function (xhr) {
        showToast(extractErrorMessage(xhr), true);
      });
  });

  $("#deal-stage-filter").on("change", loadDeals);

  // -------------------- SOAP & SYNC LOGS --------------------

  function invokeSoap(actionName, bodyXml) {
    const envelope = `<?xml version="1.0" encoding="utf-8"?>
<soapenv:Envelope xmlns:soapenv="http://schemas.xmlsoap.org/soap/envelope/"
                  xmlns:crm="http://virtuos.lab/crm/soap">
  <soapenv:Header/>
  <soapenv:Body>
    ${bodyXml}
  </soapenv:Body>
</soapenv:Envelope>`;

    $("#soap-request-xml").text(envelope);
    $("#soap-response-xml").text("Calling SOAP endpoint...");

    $.ajax({
      url: endpoint("/soap/CrmService.svc"),
      method: "POST",
      contentType: "text/xml; charset=utf-8",
      headers: {
        SOAPAction: `"http://virtuos.lab/crm/soap/ICrmSoapService/${actionName}"`
      },
      data: envelope,
      dataType: "text"
    })
      .done(function (xmlResponse) {
        $("#soap-response-xml").text(prettyFormatXml(xmlResponse));
      })
      .fail(function (xhr) {
        $("#soap-response-xml").text(xhr.responseText || extractErrorMessage(xhr));
        showToast("SOAP request failed: " + xhr.status, true);
      });
  }

  $("#btn-soap-contact").on("click", function () {
    const id = parseInt($("#soap-contact-id").val(), 10) || 1;
    invokeSoap("GetContactById", `<crm:GetContactById><crm:id>${id}</crm:id></crm:GetContactById>`);
  });

  $("#btn-soap-pipeline").on("click", function () {
    const id = parseInt($("#soap-account-id").val(), 10) || 1;
    invokeSoap(
      "GetAccountPipelineSummary",
      `<crm:GetAccountPipelineSummary><crm:accountId>${id}</crm:accountId></crm:GetAccountPipelineSummary>`
    );
  });

  function prettyFormatXml(xml) {
    let formatted = "";
    const reg = /(>)(<)(\/*)/g;
    const lines = xml.replace(reg, "$1\n$2$3").split("\n");
    let pad = 0;
    lines.forEach(function (node) {
      let indent = 0;
      if (node.match(/.+<\/\w[^>]*>$/)) {
        indent = 0;
      } else if (node.match(/^<\/\w/) && pad > 0) {
        pad -= 1;
      } else if (node.match(/^<\w([^>]*[^/])?>.*$/)) {
        indent = 1;
      }
      formatted += "  ".repeat(pad) + node + "\n";
      pad += indent;
    });
    return formatted.trim();
  }

  function loadSyncLogs() {
    return $.ajax({
      url: endpoint("/api/synclogs"),
      method: "GET",
      dataType: "json"
    }).done(function (logs) {
      if (logs.length) {
        const latest = logs[0];
        $("#kpi-last-sync").text(`${latest.recordsUpserted} upserted (${latest.status})`);
      }
      renderSyncLogs(logs);
    });
  }

  function renderSyncLogs(logs) {
    const $tbody = $("#synclogs-tbody");
    if (!logs.length) {
      $tbody.html('<tr><td colspan="6" class="empty-state">No sync runs yet. Run <code>dotnet run --project src/Connector</code>.</td></tr>');
      return;
    }

    const rows = logs.map((l) => `
      <tr>
        <td><strong>${escapeHtml(l.sourceSystem)}</strong></td>
        <td>${l.recordsFetched}</td>
        <td>${l.recordsUpserted}</td>
        <td><span class="badge badge-connector">${escapeHtml(l.status)}</span></td>
        <td>${escapeHtml(l.message || "")}</td>
        <td>${escapeHtml(new Date(l.syncedAt).toISOString().replace("T", " ").slice(0, 19))}</td>
      </tr>`);

    $tbody.html(rows.join(""));
  }

  $("#btn-refresh-logs").on("click", loadSyncLogs);

  // -------------------- NAVIGATION & CONNECTION --------------------

  $(".tab-btn").on("click", function () {
    const target = $(this).data("tab");
    $(".tab-btn").removeClass("active");
    $(this).addClass("active");
    $(".tab-panel").removeClass("active");
    $("#" + target).addClass("active");
  });

  $("#btn-connect").on("click", function () {
    apiBase = $("#api-base-input").val().trim() || "http://localhost:5080";
    loadAll();
  });

  loadAll();
});
