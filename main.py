import dash
from dash import dcc, html, Input, Output, State, callback_context, dash_table
import requests
import plotly.graph_objects as go
import plotly.express as px
from datetime import datetime, timedelta
import pandas as pd

app = dash.Dash(__name__)
app.title = "Lizenzanalyse Dashboard"

DEFAULT_FROM = "2025-01-01"
DEFAULT_TO = "2025-04-30"

app.layout = html.Div([
    html.Div([
        html.H1("Lizenz-Dashboard", style={"margin": "0", "color": "#2c3e50"}),
        html.Div([
            html.Span("Letzte Aktualisierung: ", style={"fontSize": "14px", "color": "#7f8c8d"}),
            html.Span(id="sync-status", style={"fontSize": "14px", "fontWeight": "bold", "color": "#27ae60"})
        ])
    ], style={"display": "flex", "justifyContent": "space-between", "alignItems": "center", 
              "padding": "20px", "backgroundColor": "#ecf0f1", "marginBottom": "20px"}),
    
    html.Div([
        html.Label("Analysezeitraum:", style={"fontWeight": "bold", "marginRight": "10px"}),
        dcc.DatePickerRange(
            id="date-range",
            start_date=DEFAULT_FROM,
            end_date=DEFAULT_TO,
            display_format="DD.MM.YYYY",
            style={"marginRight": "20px"}
        ),
        html.Button("Analyse aktualisieren", id="load-button", n_clicks=0,
                   style={"backgroundColor": "#3498db", "color": "white", "border": "none",
                          "padding": "10px 20px", "borderRadius": "5px", "cursor": "pointer"})
    ], style={"display": "flex", "alignItems": "center", "marginBottom": "30px", "padding": "0 20px"}),

    dcc.Loading([
        html.Div([
            html.Div([
                dcc.Graph(id="sankey-diagram", style={"height": "600px"})
            ], style={"width": "49%", "display": "inline-block", "verticalAlign": "top", "marginRight": "1%"}),
            
            html.Div([
                dcc.Graph(id="pie-chart", style={"height": "600px"})
            ], style={"width": "49%", "display": "inline-block", "verticalAlign": "top", "marginLeft": "1%"})
        ], style={"marginBottom": "30px", "width": "100%"}),
        
        html.Div([
            html.Div([
                dcc.Graph(id="rules-bar-chart", style={"height": "500px"})
            ], style={"width": "49%", "display": "inline-block", "verticalAlign": "top", "marginRight": "1%"}),
            
            html.Div([
                dcc.Graph(id="license-details-chart", style={"height": "500px"})
            ], style={"width": "49%", "display": "inline-block", "verticalAlign": "top", "marginLeft": "1%"})
        ], style={"marginBottom": "30px", "width": "100%"}),
        
        html.Div([
            html.H3("Drill-Down: Betroffene Nutzer", style={"marginTop": "30px", "color": "#2c3e50"}),
            html.Div(id="selected-info", style={"marginBottom": "15px", "padding": "10px", 
                                               "backgroundColor": "#f8f9fa", "borderRadius": "5px"}),
            dash_table.DataTable(
                id="users-table",
                columns=[
                    {"name": "Nutzer-ID", "id": "id"},
                    {"name": "Aktuelle Lizenz", "id": "currentLicense"},
                    {"name": "Empfohlene Lizenz", "id": "recommendedLicense"},
                    {"name": "Aktion", "id": "reason"},
                    {"name": "Regel", "id": "rule"}
                ],
                style_cell={"textAlign": "left", "padding": "10px"},
                style_header={"backgroundColor": "#3498db", "color": "white", "fontWeight": "bold"},
                style_data_conditional=[
                    {
                        "if": {"filter_query": "{reason} = Downgrade"},
                        "backgroundColor": "#fff3cd",
                        "color": "black"
                    },
                    {
                        "if": {"filter_query": "{reason} = Entfernen"},
                        "backgroundColor": "#f8d7da",
                        "color": "black"
                    }
                ],
                sort_action="native"
            )
        ], style={"padding": "0 20px", "width":"50%"})
    ], type="circle"),
    
    dcc.Store(id="chart-data")
], style={"fontFamily": "Arial, sans-serif"})



@app.callback(
    Output("sync-status", "children"),
    Input("load-button", "n_clicks")
)
def update_sync_status(n_clicks):
    return "10.07.2025 09:33:08"

@app.callback(
    [Output("sankey-diagram", "figure"),
     Output("rules-bar-chart", "figure"),
     Output("pie-chart", "figure"),
     Output("license-details-chart", "figure"),
     Output("chart-data", "data")],
    Input("load-button", "n_clicks"),
    State("date-range", "start_date"),
    State("date-range", "end_date")
)
def update_dashboard(n_clicks, start_date, end_date):
    url = f"http://localhost:5000/api/nrules?from={start_date}&to={end_date}"
    try:
        response = requests.get(url)
        response.raise_for_status()
        data = response.json()
    except Exception as e:
        err_fig = go.Figure()
        err_fig.update_layout(title=f"Fehler beim Laden der Daten: {e}")
        return err_fig, err_fig, err_fig, err_fig, {}

    total_licenses = sum(item["totallyAvailable"] for item in data)
    total_assigned = sum(item["currentlyAssigned"] for item in data)
    total_not_assigned = sum(item["notAssigned"] for item in data)
    
    downgrades = 0
    removals = 0
    keeps = 0
    
    user_details = []
    
    for entry in data:
        license_type = entry["license"]
        
        not_assigned = entry.get("notAssigned", 0)
        removals += not_assigned
        
        for user in entry.get("assignments", []):
            user_detail = {
                "id": user["id"],
                "currentLicense": license_type,
                "recommendedLicense": user.get("recommendedLicense", license_type),
                "licenseGroup": license_type
            }
            
            if user.get("shouldDowngrade"):
                user_detail["reason"] = "Downgrade"
                user_detail["rule"] = "Überlizenzierung erkannt"
                downgrades += 1
            elif user.get("noLoginAvailable"):
                user_detail["reason"] = "Entfernen"
                user_detail["rule"] = "Keine Login-Aktivität"
                removals += 1
            else:
                user_detail["reason"] = "Behalten"
                user_detail["rule"] = "Angemessene Nutzung"
                keeps += 1
            
            user_details.append(user_detail)
    
    potential_savings = downgrades + removals

    nodes, links, node_map, node_idx = [], [], {}, 0
    
    def get_node_id(name):
        nonlocal node_idx
        if name not in node_map:
            node_map[name] = node_idx
            nodes.append(name)
            node_idx += 1
        return node_map[name]

    for entry in data:
        license_type = entry["license"]
        source_id = get_node_id(f"IST: {license_type}")
        
        not_assigned = entry.get("notAssigned", 0)
        if not_assigned > 0:
            target = get_node_id("ENTFERNEN (nicht zugewiesen)")
            links.append({"source": source_id, "target": target, "value": not_assigned})
        
        for user in entry.get("assignments", []):
            if user.get("shouldDowngrade"):
                recommended = user.get("recommendedLicense", "TEAM")
                target = get_node_id(f"ÜBERLIZENZIERT (Empfohlene Lizenz: {recommended})")
            elif user.get("noLoginAvailable"):
                target = get_node_id("ENTFERNEN (keine Aktivität)")
            else:
                target = get_node_id(f"BEHALTEN: {license_type}")
            
            links.append({"source": source_id, "target": target, "value": 1})

    sankey_fig = go.Figure(data=[go.Sankey(
        node=dict(
            label=nodes,
            pad=15,
            thickness=20,
            line=dict(color="black", width=0.5),
            color=["#3498db" if "IST:" in node else "#27ae60" if "ÜBERLIZENZIERT" in node 
                   else "#2ecc71" if "BEHALTEN:" in node else "#e74c3c" for node in nodes]
        ),
        link=dict(
            source=[l["source"] for l in links],
            target=[l["target"] for l in links],
            value=[l["value"] for l in links],
            color="rgba(52, 152, 219, 0.3)"
        )
    )])
    sankey_fig.update_layout(
        title="Lizenzfluss: Ist-Zustand → Empfohlener Ziel-Zustand",
        font_size=12,
        height=600
    )

    rules_data = {"Lizenzklasse": [], "Überlizenziert": [], "Keine Aktivität": [], "Nicht zugewiesen": []}
    
    for entry in data:
        license_type = entry["license"]
        rules_data["Lizenzklasse"].append(license_type)
        
        downgrades_count = sum(1 for user in entry.get("assignments", []) if user.get("shouldDowngrade"))
        no_login_count = sum(1 for user in entry.get("assignments", []) if user.get("noLoginAvailable"))
        not_assigned_count = entry.get("notAssigned", 0)
        
        rules_data["Überlizenziert"].append(downgrades_count)
        rules_data["Keine Aktivität"].append(no_login_count)
        rules_data["Nicht zugewiesen"].append(not_assigned_count)

    rules_fig = go.Figure()
    rules_fig.add_trace(go.Bar(name="Überlizenziert", x=rules_data["Lizenzklasse"], 
                              y=rules_data["Überlizenziert"], marker_color="#f39c12",
                              hovertemplate="<b>%{x}</b><br>Überlizenziert: %{y}<br>Regel: Nutzung rechtfertigt niedrigere Lizenz<extra></extra>"))
    rules_fig.add_trace(go.Bar(name="Keine Aktivität", x=rules_data["Lizenzklasse"], 
                              y=rules_data["Keine Aktivität"], marker_color="#e74c3c",
                              hovertemplate="<b>%{x}</b><br>Keine Aktivität: %{y}<br>Regel: Kein Login in Analysezeitraum<extra></extra>"))
    rules_fig.add_trace(go.Bar(name="Nicht zugewiesen", x=rules_data["Lizenzklasse"], 
                              y=rules_data["Nicht zugewiesen"], marker_color="#95a5a6",
                              hovertemplate="<b>%{x}</b><br>Nicht zugewiesen: %{y}<br>Regel: Lizenz verfügbar aber ungenutzt<extra></extra>"))
    
    rules_fig.update_layout(
        title="Angewandte Bewertungsregeln pro Lizenzklasse",
        barmode="stack",
        xaxis_title="Lizenzklasse",
        yaxis_title="Anzahl",
        height=500,
        hovermode="closest"
    )

    user_removals = sum(1 for user in user_details if user["reason"] == "Entfernen")
    
    pie_data = {
        "Behalten": keeps,
        "Überlizenziert": downgrades,
        "Nicht zugewiesen": total_not_assigned,
        "Keine Aktivität": user_removals,

    }
    
    pie_fig = px.pie(
        names=list(pie_data.keys()),
        values=list(pie_data.values()),
        title="Gesamtverteilung der Optimierungsempfehlungen",
        color_discrete_map={
            "Behalten": "#27ae60",
            "Überlizenziert": "#f39c12", 
            "Nicht zugewiesen": "#95a5a6",
            "Keine Aktivität": "#e74c3c",
        }
    )
    pie_fig.update_traces(
        hovertemplate="<b>%{label}</b><br>Anzahl: %{value}<br>Anteil: %{percent}<extra></extra>"
    )

    license_details_data = []
    for entry in data:
        current_assigned = entry["currentlyAssigned"]
        downgrades_for_license = sum(1 for user in entry.get("assignments", []) if user.get("shouldDowngrade"))
        removals_for_license = sum(1 for user in entry.get("assignments", []) if user.get("noLoginAvailable"))
        
        actually_needed = current_assigned - downgrades_for_license - removals_for_license
        
        license_details_data.append({
            "Lizenzklasse": entry["license"],
            "Verfügbar": entry["totallyAvailable"],
            "Zugewiesen": current_assigned,
            "Benötigt": max(0, actually_needed)
        })
    
    df_details = pd.DataFrame(license_details_data)
    
    details_fig = go.Figure()
    details_fig.add_trace(go.Bar(name="Verfügbar", x=df_details["Lizenzklasse"], y=df_details["Verfügbar"], 
                                marker_color="#3498db", opacity=0.7,
                                hovertemplate="<b>%{x}</b><br>Verfügbar: %{y}<br>Gesamtanzahl verfügbarer Lizenzen<extra></extra>"))
    details_fig.add_trace(go.Bar(name="Zugewiesen", x=df_details["Lizenzklasse"], y=df_details["Zugewiesen"], 
                                marker_color="#27ae60",
                                hovertemplate="<b>%{x}</b><br>Zugewiesen: %{y}<br>Aktuell an Nutzer zugewiesene Lizenzen<extra></extra>"))
    details_fig.add_trace(go.Bar(name="Tatsächlich benötigt", x=df_details["Lizenzklasse"], y=df_details["Benötigt"], 
                                marker_color="#e74c3c", opacity=0.8,
                                hovertemplate="<b>%{x}</b><br>Benötigt: %{y}<br>Nach Optimierung tatsächlich benötigte Lizenzen<extra></extra>"))
    
    details_fig.update_layout(
        title="Lizenzverteilung: Verfügbar vs. Zugewiesen vs. Benötigt",
        barmode="group",
        height=500,
        xaxis_title="Lizenzklasse",
        yaxis_title="Anzahl Lizenzen",
        hovermode="closest"
    )

    return sankey_fig, rules_fig, pie_fig, details_fig, {"users": user_details}

@app.callback(
    [Output("users-table", "data"),
     Output("selected-info", "children")],
    [Input("sankey-diagram", "clickData"),
     Input("rules-bar-chart", "clickData"),
     Input("pie-chart", "clickData"),
     Input("license-details-chart", "clickData")],
    State("chart-data", "data")
)
def update_drill_down(sankey_click, rules_click, pie_click, details_click, stored_data):
    if not stored_data or "users" not in stored_data:
        return [], "Keine Daten verfügbar für Drill-Down."
    
    ctx = callback_context
    if not ctx.triggered:
        return [], "Klicken Sie auf ein Diagrammelement für Details zu den betroffenen Nutzern."
    
    users_data = stored_data["users"]
    filtered_users = []
    info_text = ""
    
    trigger_id = ctx.triggered[0]["prop_id"].split(".")[0]
    
    if trigger_id == "sankey-diagram" and sankey_click:
        clicked_node = sankey_click["points"][0]["label"]
        
        if "IST:" in clicked_node:
            license_type = clicked_node.replace("IST: ", "")
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type]
            info_text = f"Alle Nutzer mit {license_type} Lizenz: {len(filtered_users)} Nutzer"
        elif "ZIEL:" in clicked_node:
            target_license = clicked_node.replace("ZIEL: ", "")
            filtered_users = [u for u in users_data if u["recommendedLicense"] == target_license and u["reason"] == "Downgrade"]
            info_text = f"Nutzer die zu {target_license} wechseln sollen: {len(filtered_users)} Nutzer"
        elif "BEHALTEN:" in clicked_node:
            license_type = clicked_node.replace("BEHALTEN: ", "")
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type and u["reason"] == "Behalten"]
            info_text = f"Nutzer die {license_type} behalten: {len(filtered_users)} Nutzer"
        elif "ENTFERNEN" in clicked_node:
            if "nicht zugewiesen" in clicked_node:
                info_text = "Nicht zugewiesene Lizenzen (keine Nutzer betroffen)"
                filtered_users = []
            else:
                filtered_users = [u for u in users_data if u["reason"] == "Entfernen"]
                info_text = f"Nutzer ohne Login-Aktivität: {len(filtered_users)} Nutzer"
    
    elif trigger_id == "rules-bar-chart" and rules_click:
        license_type = rules_click["points"][0]["x"]
        try:
            rule_type = rules_click["points"][0]["fullData"]["name"]
        except KeyError:
            try:
                rule_type = rules_click["points"][0]["data"]["name"]
            except KeyError:
                curve_number = rules_click["points"][0]["curveNumber"]
                rule_types = ["Überlizenziert", "Keine Aktivität", "Nicht zugewiesen"]
                rule_type = rule_types[curve_number] if curve_number < len(rule_types) else "Unbekannt"
        
        if rule_type == "Überlizenziert":
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type and u["reason"] == "Downgrade"]
            info_text = f"Nutzer mit Überlizenziert bei {license_type}: {len(filtered_users)} Nutzer"
        elif rule_type == "Keine Aktivität":
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type and u["reason"] == "Entfernen"]
            info_text = f"Nutzer ohne Login-Aktivität bei {license_type}: {len(filtered_users)} Nutzer"
        elif rule_type == "Nicht zugewiesen":
            info_text = f"Nicht zugewiesene {license_type} Lizenzen (keine Nutzer betroffen)"
            filtered_users = []
    
    elif trigger_id == "pie-chart" and pie_click:
        category = pie_click["points"][0]["label"]
        
        if category == "Downgrade":
            filtered_users = [u for u in users_data if u["reason"] == "Downgrade"]
            info_text = f"Alle Nutzer mit Downgrade-Empfehlung: {len(filtered_users)} Nutzer"
        elif category == "Entfernen (Nutzer)":
            filtered_users = [u for u in users_data if u["reason"] == "Entfernen"]
            info_text = f"Alle Nutzer mit Entfernen-Empfehlung: {len(filtered_users)} Nutzer"
        elif category == "Behalten":
            filtered_users = [u for u in users_data if u["reason"] == "Behalten"]
            info_text = f"Alle Nutzer mit Behalten-Empfehlung: {len(filtered_users)} Nutzer"
        elif category == "Nicht zugewiesen":
            info_text = "Nicht zugewiesene Lizenzen (keine Nutzer betroffen)"
            filtered_users = []
    
    elif trigger_id == "license-details-chart" and details_click:
        license_type = details_click["points"][0]["x"]
        try:
            chart_type = details_click["points"][0]["fullData"]["name"]
        except KeyError:
            try:
                chart_type = details_click["points"][0]["data"]["name"]
            except KeyError:
                curve_number = details_click["points"][0]["curveNumber"]
                chart_types = ["Verfügbar", "Zugewiesen", "Tatsächlich benötigt"]
                chart_type = chart_types[curve_number] if curve_number < len(chart_types) else "Unbekannt"
        
        if chart_type == "Verfügbar":
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type]
            info_text = f"Alle Nutzer mit {license_type} Lizenz: {len(filtered_users)} Nutzer"
        elif chart_type == "Zugewiesen":
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type]
            info_text = f"Aktuell zugewiesene {license_type} Nutzer: {len(filtered_users)} Nutzer"
        elif chart_type == "Tatsächlich benötigt":
            filtered_users = [u for u in users_data if u["licenseGroup"] == license_type and u["reason"] == "Behalten"]
            info_text = f"Nutzer die {license_type} tatsächlich benötigen: {len(filtered_users)} Nutzer"
    
    table_data = []
    for user in filtered_users:
        table_data.append({
            "id": f"User-{user['id'][:8]}***",
            "currentLicense": user["currentLicense"],
            "recommendedLicense": user["recommendedLicense"],
            "reason": user["reason"],
            "rule": user["rule"]
        })
    
    info_element = html.Div([
        html.Strong("Ausgewählte Kategorie: "),
        html.Span(info_text, style={"color": "#2c3e50"})
    ]) if info_text else html.Span("Klicken Sie auf ein Diagrammelement für Details.")
    
    return table_data, info_element

if __name__ == "__main__":
    app.run(debug=True, port=8050)